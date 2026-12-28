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
