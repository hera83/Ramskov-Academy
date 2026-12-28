using web.Extensions;
using web.Infrastructure.Slides;
using web.Managers.Courses;
using web.Managers.Courses.Dtos;
using web.Managers.CourseSlides.Dtos;
using web.Managers.CourseSlides.Interfaces;
using web.Repositories.Courses.Dtos;
using web.Repositories.Courses.Interfaces;

namespace web.Managers.CourseSlides;

/// <summary>Rettelser af slides, noter og tider på kursussiden. Hver ændring kræver den udgave, den er lavet ud fra, så to ikke overskriver hinanden.</summary>
public class CourseSlideManager(ICourseRepository courseRepository, ILogger<CourseSlideManager> logger) : ICourseSlideManager
{
    public Task<ChangedSlidesDto> SaveNotesAsync(string slug, Guid slideId, string notes, Guid version, Guid? userId, CancellationToken cancellationToken = default) =>
        ChangeSlideAsync(slug, slideId, version, "notes", slide => slide.Notes = notes.ReplaceLineEndings("\n").Trim(), userId, cancellationToken);

    public Task<ChangedSlidesDto> SaveMinutesAsync(string slug, Guid slideId, double? minutes, Guid version, Guid? userId, CancellationToken cancellationToken = default) =>
        ChangeSlideAsync(slug, slideId, version, "minutes", slide => slide.Minutes = minutes, userId, cancellationToken);

    public async Task<ChangedSlidesDto> SaveDurationAsync(string slug, int durationMinutes, Guid version, Guid? userId, CancellationToken cancellationToken = default) =>
        await courseRepository.GetBySlugAsync(slug, cancellationToken) is { } course
            ? await SaveAsync(course, course.Slides, durationMinutes, version, "duration", userId, cancellationToken)
            : new ChangedSlidesDto { Result = CourseSlidesResult.NotFound };

    public async Task<ChangedSlidesDto> SaveAllAsync(string slug, IReadOnlyList<EditSlideDto> slides, Guid version, Guid? userId, CancellationToken cancellationToken = default)
    {
        if (await courseRepository.GetBySlugAsync(slug, cancellationToken) is not { } course)
        {
            return new ChangedSlidesDto { Result = CourseSlidesResult.NotFound };
        }

        var existing = course.Slides.ToDictionary(x => x.Id);
        var ids = slides.Where(x => x.Id is not null).Select(x => x.Id!.Value).ToList();
        if (course.SlidesVersion != version || ids.Distinct().Count() != ids.Count || !ids.All(existing.ContainsKey))
        {
            return new ChangedSlidesDto { Result = CourseSlidesResult.Changed };
        }

        // Et slettet slides fil får ikke en ny ejer i samme ændring.
        var paths = course.Slides.Select(x => x.FilePath).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var next = slides.Select(edited =>
        {
            var slide = edited.Id is { } id ? existing[id] : new CourseSlideDto { FilePath = NewPath(paths), Notes = edited.Notes.ReplaceLineEndings("\n").Trim(), Minutes = edited.Minutes };
            slide.Title = edited.Title.Trim();
            slide.Html = edited.Html is null ? slide.Html : SlideRenderer.Clean(edited.Html);
            return slide;
        }).ToList();
        return await SaveAsync(course, next, course.DurationMinutes, version, "slides", userId, cancellationToken);
    }

    public async Task<AddedAssetDto> AddAssetAsync(string slug, CourseUploadDto upload, Guid? userId, CancellationToken cancellationToken = default)
    {
        if (await courseRepository.GetBySlugAsync(slug, cancellationToken) is not { } course)
        {
            return new AddedAssetDto { Result = CourseSlidesResult.NotFound };
        }

        var name = upload.FileName.ToSafeFileName();
        var path = CourseFormat.AssetFolder + (name.StartsWith('.') || !CourseFormat.IsValidPath(CourseFormat.AssetFolder + name) ? "billede" + Path.GetExtension(upload.FileName).ToLowerInvariant() : name);
        if (Check(path, upload) is { } problem)
        {
            return new AddedAssetDto { Result = problem };
        }

        // Slides og course.json tæller med, så kurset stadig kan uploades igen som ZIP.
        if (course.Files.Count + course.Slides.Count + 1 >= CourseLimits.MaxFilesPerCourse)
        {
            return new AddedAssetDto { Result = CourseSlidesResult.TooManyFiles };
        }

        path = CourseUpgrader.UniquePath(path, x => course.Files.Any(f => f.CoursePath.Equals(x, StringComparison.OrdinalIgnoreCase)));
        var file = new SaveCourseFileDto { CoursePath = path, OpenRead = upload.OpenRead };
        if (!await courseRepository.UpdateFilesAsync(slug, new UpdateCourseFilesDto { Added = [file] }, cancellationToken) ||
            (await courseRepository.GetBySlugAsync(slug, cancellationToken))?.Files.FirstOrDefault(x => x.CoursePath == path) is not { } added)
        {
            return new AddedAssetDto { Result = CourseSlidesResult.NotFound };
        }

        logger.LogInformation("Added {Path} to course {Slug} by user {UserId}", path, slug, userId);
        return new AddedAssetDto { Result = CourseSlidesResult.Success, FileId = added.Id, Path = path };
    }

    private static CourseSlidesResult? Check(string path, CourseUploadDto upload)
    {
        if (!CourseFormat.IsValidPath(path) || !CourseFormat.IsMedia(path))
        {
            return CourseSlidesResult.InvalidFile;
        }

        using var stream = upload.OpenRead();
        return stream.Length > CourseLimits.MaxDocumentBytes ? CourseSlidesResult.TooLarge
            : CourseDocumentChecker.IsValid(path, stream) ? null : CourseSlidesResult.InvalidFile;
    }

    private static string NewPath(HashSet<string> taken)
    {
        for (var number = taken.Count + 1; ; number++)
        {
            var path = $"{CourseFormat.SlideFolder}{number:00}.html";
            if (taken.Add(path))
            {
                return path;
            }
        }
    }

    private async Task<ChangedSlidesDto> ChangeSlideAsync(string slug, Guid slideId, Guid version, string what, Action<CourseSlideDto> change, Guid? userId, CancellationToken cancellationToken)
    {
        var course = await courseRepository.GetBySlugAsync(slug, cancellationToken);
        if (course is not null && course.SlidesVersion != version)
        {
            return new ChangedSlidesDto { Result = CourseSlidesResult.Changed };
        }

        if (course?.Slides.FirstOrDefault(x => x.Id == slideId) is not { } slide)
        {
            return new ChangedSlidesDto { Result = CourseSlidesResult.NotFound };
        }

        change(slide);
        return await SaveAsync(course, course.Slides, course.DurationMinutes, version, $"{what} on slide {slide.Number}", userId, cancellationToken);
    }

    private async Task<ChangedSlidesDto> SaveAsync(CourseDto course, List<CourseSlideDto> slides, int durationMinutes, Guid version, string what, Guid? userId, CancellationToken cancellationToken)
    {
        var next = await courseRepository.UpdateSlidesAsync(course.Slug, new UpdateCourseSlidesDto { Version = version, DurationMinutes = durationMinutes, Slides = slides }, cancellationToken);
        if (next is null)
        {
            return new ChangedSlidesDto { Result = CourseSlidesResult.Changed };
        }

        logger.LogInformation("Changed {What} in course {Slug} by user {UserId}", what, course.Slug, userId);
        return new ChangedSlidesDto { Result = CourseSlidesResult.Success, Version = next.Value };
    }
}
