using System.IO.Compression;
using web.Extensions;
using web.Infrastructure.Slides;
using web.Managers.Courses.Dtos;
using web.Managers.Courses.Interfaces;
using web.Repositories.CourseImports.Dtos;
using web.Repositories.CourseImports.Interfaces;
using web.Repositories.Courses.Dtos;
using web.Repositories.Courses.Interfaces;

namespace web.Managers.Courses;

public class CourseManager(
    ICourseRepository courseRepository,
    ICourseImportRepository importRepository,
    ILogger<CourseManager> logger) : ICourseManager
{
    private static readonly TimeSpan PendingLifetime = TimeSpan.FromHours(24);

    public async Task<CourseAdminOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        var courses = await courseRepository.GetAllAsync(cancellationToken);
        var imports = await importRepository.GetAllAsync(cancellationToken);
        return new CourseAdminOverviewDto { Courses = courses, Pending = [.. imports.Select(x => ToPending(x, courses))] };
    }

    public async Task<List<CourseUploadResultDto>> UploadAsync(IReadOnlyList<CourseUploadDto> uploads, Guid? userId, CancellationToken cancellationToken = default)
    {
        List<CourseUploadResultDto> results = [];
        foreach (var upload in uploads)
        {
            var result = await UploadAsync(upload, userId, cancellationToken);
            results.Add(result);
            logger.LogInformation("Course upload by user {UserId}: {CourseCount} courses, {CoursesWithErrors} with errors, rejected: {Rejected}",
                userId, result.CourseCount, result.CoursesWithErrors, result.Error is not null);
        }

        return results;
    }

    public async Task<PendingCourseDetailsDto?> GetPendingAsync(Guid importId, CancellationToken cancellationToken = default)
    {
        var import = await importRepository.GetByIdAsync(importId, cancellationToken);
        if (import is null)
        {
            return null;
        }

        var details = new PendingCourseDetailsDto { Pending = ToPending(import, await courseRepository.GetAllAsync(cancellationToken)) };
        if (details.Pending.Exists && !import.HasErrors && await courseRepository.GetBySlugAsync(import.Slug, cancellationToken) is { } current)
        {
            using var archive = new ZipArchive(importRepository.OpenRead(import), ZipArchiveMode.Read);
            details.Changes = await CourseComparer.CompareAsync(current, Read(archive).Course, courseRepository.OpenRead, cancellationToken);
        }

        return details;
    }

    public async Task<ImportCourseResult> ImportAsync(Guid importId, bool replaceExisting, Guid? userId, CancellationToken cancellationToken = default)
    {
        var import = await importRepository.GetByIdAsync(importId, cancellationToken);
        if (import is null)
        {
            return ImportCourseResult.NotFound;
        }

        if (import.HasErrors)
        {
            return ImportCourseResult.HasErrors;
        }

        using (var archive = new ZipArchive(importRepository.OpenRead(import), ZipArchiveMode.Read))
        {
            // Kontrolleres igen, så intet kommer ind uden om de nuværende regler.
            var parsed = Read(archive);
            if (parsed.Report.Errors.Count > 0)
            {
                return ImportCourseResult.HasErrors;
            }

            if (replaceExisting ? !await courseRepository.ReplaceAsync(parsed.Course, cancellationToken) : !await courseRepository.CreateAsync(parsed.Course, cancellationToken))
            {
                return replaceExisting ? ImportCourseResult.CourseMissing : ImportCourseResult.AlreadyExists;
            }
        }

        logger.LogInformation("Course {Slug} was {Action} by user {UserId}", import.Slug, replaceExisting ? "replaced" : "created", userId);
        await importRepository.DeleteAsync(importId, cancellationToken);
        return ImportCourseResult.Success;
    }

    public async Task<int> ImportAllNewAsync(Guid? userId, CancellationToken cancellationToken = default)
    {
        var overview = await GetOverviewAsync(cancellationToken);
        var count = 0;
        foreach (var pending in overview.Pending.Where(x => x.IsReadyAsNew))
        {
            // Er kurset kommet til i mellemtiden, bliver det stående som ventende.
            if (await ImportAsync(pending.Import.Id, replaceExisting: false, userId, cancellationToken) == ImportCourseResult.Success)
            {
                count++;
            }
        }

        return count;
    }

    public Task<bool> DiscardAsync(Guid importId, CancellationToken cancellationToken = default) =>
        importRepository.DeleteAsync(importId, cancellationToken);

    public async Task<CourseDownloadDto?> DownloadAsync(IReadOnlyCollection<string>? slugs, CancellationToken cancellationToken = default)
    {
        var all = (await courseRepository.GetAllAsync(cancellationToken)).Select(x => x.Slug).ToList();
        var selected = slugs is null ? all : [.. all.Where(slugs.Contains)];
        if (selected.Count == 0)
        {
            return null;
        }

        return new CourseDownloadDto
        {
            FileName = selected.Count == 1 ? $"{selected[0]}.zip" : $"academy-kurser-{DateTime.Now:yyyy-MM-dd}.zip",
            Content = await CreateZipAsync(async archive =>
            {
                foreach (var slug in selected)
                {
                    if (await courseRepository.GetBySlugAsync(slug, cancellationToken) is { } course)
                    {
                        await CoursePackageWriter.WriteAsync(archive, ToSaveCourse(course), cancellationToken);
                    }
                }
            }, cancellationToken)
        };
    }

    public async Task<CourseDownloadDto?> DownloadFolderAsync(string slug, string folder, CancellationToken cancellationToken = default)
    {
        var course = await courseRepository.GetBySlugAsync(slug, cancellationToken);
        var files = course?.Files.Where(x => CourseFormat.IsDocument(x.CoursePath) && x.CoursePath.StartsWith(folder + "/", StringComparison.Ordinal)).ToList() ?? [];
        return files.Count == 0 ? null : new CourseDownloadDto
        {
            FileName = $"{CourseFormat.NameOf(folder)}.zip",
            Content = await CreateZipAsync(async archive =>
            {
                foreach (var file in files)
                {
                    await using var source = courseRepository.OpenRead(file);
                    await CoursePackageWriter.WriteEntryAsync(archive, file.CoursePath[(folder.LastIndexOf('/') + 1)..], source, cancellationToken);
                }
            }, cancellationToken)
        };
    }

    public async Task<CourseDocumentDto?> GetDocumentAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        var course = await courseRepository.GetByFileIdAsync(fileId, cancellationToken);
        var file = course?.Files.FirstOrDefault(x => x.Id == fileId && CourseFormat.IsDocument(x.CoursePath));
        if (course is null || file is null)
        {
            return null;
        }

        var references = new CourseReferences(course.Files.Select(x => x.CoursePath));
        return new CourseDocumentDto
        {
            CourseSlug = course.Slug,
            CourseTitle = course.Title,
            File = file,
            CanDelete = true,
            MentionedOnSlides = [.. course.Slides
                .Where(x => references.Find(SlideNotes.WithoutUrls(x.Notes)).Concat(references.Find(SlideNotes.WithoutUrls(SlideRenderer.Render(x.Html, _ => null).Text)))
                    .Any(reference => reference.FilePath == file.CoursePath))
                .Select(x => x.Number)]
        };
    }

    public async Task<AddedCourseDocumentDto> AddDocumentAsync(string slug, bool isExercise, CourseUploadDto upload, Guid? userId, CancellationToken cancellationToken = default)
    {
        var course = await courseRepository.GetBySlugAsync(slug, cancellationToken);
        if (course is null)
        {
            return new AddedCourseDocumentDto { Result = SaveCourseDocumentResult.NotFound };
        }

        if (!CourseDocumentChecker.AllowedExtensions.Contains(Path.GetExtension(upload.FileName), StringComparer.OrdinalIgnoreCase))
        {
            return new AddedCourseDocumentDto { Result = SaveCourseDocumentResult.TypeNotAllowed };
        }

        var name = upload.FileName.ToSafeFileName();
        if (name.Length == 0)
        {
            return new AddedCourseDocumentDto { Result = SaveCourseDocumentResult.InvalidName };
        }

        // Navnet skal være det eneste i hele kurset. Ellers kan en note, der kun nævner filnavnet, pege på to dokumenter.
        if (course.Files.FirstOrDefault(x => CourseFormat.IsDocument(x.CoursePath) && x.OriginalFileName.Equals(name, StringComparison.OrdinalIgnoreCase)) is { } existing)
        {
            return new AddedCourseDocumentDto { Result = SaveCourseDocumentResult.AlreadyExists, File = existing };
        }

        // Slides og course.json tæller med, så kurset stadig kan uploades igen som ZIP.
        if (course.Files.Count + course.Slides.Count + 1 >= CourseLimits.MaxFilesPerCourse)
        {
            return new AddedCourseDocumentDto { Result = SaveCourseDocumentResult.TooManyFiles };
        }

        if (Check(name, upload) is { } problem)
        {
            return new AddedCourseDocumentDto { Result = problem };
        }

        var path = (isExercise ? CourseFormat.ExerciseFolder : CourseFormat.InstructorFolder) + name;
        var file = await courseRepository.AddFileAsync(slug, new SaveCourseFileDto { CoursePath = path, OpenRead = upload.OpenRead }, cancellationToken);
        if (file is null)
        {
            return new AddedCourseDocumentDto { Result = SaveCourseDocumentResult.NotFound };
        }

        logger.LogInformation("Document {Path} was added to course {Slug} by user {UserId}", path, slug, userId);
        return new AddedCourseDocumentDto { Result = SaveCourseDocumentResult.Success, File = file };
    }

    public async Task<SaveCourseDocumentResult> ReplaceDocumentAsync(Guid fileId, CourseUploadDto upload, Guid? userId, CancellationToken cancellationToken = default)
    {
        var file = await courseRepository.GetFileAsync(fileId, cancellationToken);
        if (file is null || !CourseFormat.IsDocument(file.CoursePath))
        {
            return SaveCourseDocumentResult.NotFound;
        }

        if (!Path.GetExtension(upload.FileName).Equals(Path.GetExtension(file.CoursePath), StringComparison.OrdinalIgnoreCase))
        {
            return SaveCourseDocumentResult.DifferentType;
        }

        if (Check(file.OriginalFileName, upload) is { } problem)
        {
            return problem;
        }

        if (await courseRepository.ReplaceFileAsync(fileId, upload.OpenRead, cancellationToken) is null)
        {
            return SaveCourseDocumentResult.NotFound;
        }

        logger.LogInformation("Document {FileId} ({Path}) was replaced by user {UserId}", fileId, file.CoursePath, userId);
        return SaveCourseDocumentResult.Success;
    }

    public async Task<DeleteCourseDocumentResult> DeleteDocumentAsync(Guid fileId, Guid? userId, CancellationToken cancellationToken = default)
    {
        var file = await courseRepository.GetFileAsync(fileId, cancellationToken);
        if (file is null || !CourseFormat.IsDocument(file.CoursePath))
        {
            return DeleteCourseDocumentResult.NotFound;
        }

        if (!await courseRepository.DeleteFileAsync(fileId, cancellationToken))
        {
            return DeleteCourseDocumentResult.NotFound;
        }

        logger.LogInformation("Document {FileId} ({Path}) was deleted by user {UserId}", fileId, file.CoursePath, userId);
        return DeleteCourseDocumentResult.Success;
    }

    private static SaveCourseDocumentResult? Check(string fileName, CourseUploadDto upload)
    {
        using var stream = upload.OpenRead();
        return stream.Length == 0 ? SaveCourseDocumentResult.Empty
            : stream.Length > CourseLimits.MaxDocumentBytes ? SaveCourseDocumentResult.TooLarge
            : CourseDocumentChecker.IsValid(fileName, stream) ? null : SaveCourseDocumentResult.Invalid;
    }

    private static async Task<Stream> CreateZipAsync(Func<ZipArchive, Task> write, CancellationToken cancellationToken)
    {
        // En midlertidig fil: så får browseren størrelsen, og en fejl ses, før downloaden begynder.
        var content = new FileStream(Path.Combine(Path.GetTempPath(), $"academy-{Guid.NewGuid():N}.zip"), FileMode.CreateNew, FileAccess.ReadWrite,
            FileShare.None, 81920, FileOptions.Asynchronous | FileOptions.DeleteOnClose);
        try
        {
            await using (var archive = await ZipArchive.CreateAsync(content, ZipArchiveMode.Create, leaveOpen: true, entryNameEncoding: null, cancellationToken))
            {
                await write(archive);
            }

            content.Position = 0;
            return content;
        }
        catch
        {
            await content.DisposeAsync();
            throw;
        }
    }

    public async Task<bool> DeleteAsync(string slug, Guid? userId, CancellationToken cancellationToken = default)
    {
        if (!await courseRepository.DeleteAsync(slug, cancellationToken))
        {
            return false;
        }

        logger.LogInformation("Course {Slug} was deleted by user {UserId}", slug, userId);
        return true;
    }

    public async Task UpgradeAllAsync(CancellationToken cancellationToken = default)
    {
        foreach (var item in (await courseRepository.GetAllAsync(cancellationToken)).Where(x => x.FormatVersion < CourseFormat.CurrentVersion))
        {
            try
            {
                var course = ToSaveCourse((await courseRepository.GetBySlugAsync(item.Slug, cancellationToken))!);
                // Word-filerne kan ikke genskabes ud fra Markdown, så kurset gemmes, som det var.
                var backup = await courseRepository.SaveBackupAsync($"{item.Slug}-format-1", (target, token) => WriteAsync(target, course, token), cancellationToken);
                var (converted, broken) = CourseUpgrader.Upgrade(course);
                await courseRepository.ReplaceAsync(course, cancellationToken);
                logger.LogInformation("Course {Slug} was upgraded to format {Version}: {Converted} Word files converted, {Broken} kept. Backup: {Backup}",
                    item.Slug, CourseFormat.CurrentVersion, converted, broken.Count, backup);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Et kursus, der ikke kan opgraderes, må ikke holde de andre nede. Det prøves igen ved næste opstart.
                logger.LogError(ex, "Course {Slug} could not be upgraded", item.Slug);
            }
        }
    }

    public async Task CleanupAsync(CancellationToken cancellationToken = default)
    {
        var expired = await importRepository.DeleteOlderThanAsync(DateTime.UtcNow - PendingLifetime, cancellationToken);
        var orphans = await courseRepository.DeleteOrphanFilesAsync(cancellationToken);
        if (expired + orphans > 0)
        {
            logger.LogInformation("Removed {Expired} expired course uploads and {Orphans} files without a row", expired, orphans);
        }
    }

    private async Task<CourseUploadResultDto> UploadAsync(CourseUploadDto upload, Guid? userId, CancellationToken cancellationToken)
    {
        var result = new CourseUploadResultDto { FileName = upload.FileName };
        await using var stream = upload.OpenRead();
        ZipArchive archive;
        try
        {
            archive = new ZipArchive(stream, ZipArchiveMode.Read);
            _ = archive.Entries.Count;
        }
        catch (Exception ex) when (ex is InvalidDataException or ArgumentOutOfRangeException)
        {
            // ArgumentOutOfRangeException: filen er kortere end den mindste ZIP, eller dens oversigt peger uden for filen.
            result.Error = "Filen er ikke en ZIP-fil, eller den er ødelagt.";
            return result;
        }

        using (archive)
        {
            (var packages, result.SkippedFiles, result.Error) = CoursePackageSplitter.Split(archive);
            foreach (var package in packages)
            {
                var parsed = CoursePackageParser.Parse(package);
                var hasErrors = parsed.Report.Errors.Count > 0;
                await importRepository.CreateAsync(new CreateCourseImportDto
                {
                    Slug = package.FolderName.Length > 200 ? package.FolderName[..200] : package.FolderName,
                    OriginalFileName = upload.FileName,
                    UploadedByUserId = userId,
                    Report = parsed.Report,
                    WriteContent = hasErrors ? null : (target, token) => WriteAsync(target, parsed.Course, token)
                }, cancellationToken);
                result.CourseCount++;
                result.CoursesWithErrors += hasErrors ? 1 : 0;
            }
        }

        return result;
    }

    private static async Task WriteAsync(Stream target, SaveCourseDto course, CancellationToken cancellationToken)
    {
        await using var archive = await ZipArchive.CreateAsync(target, ZipArchiveMode.Create, leaveOpen: true, entryNameEncoding: null, cancellationToken);
        await CoursePackageWriter.WriteAsync(archive, course, cancellationToken);
    }

    // En ventende ZIP er skrevet af WriteAsync og har altid præcis ét kursus.
    private static ParsedCourse Read(ZipArchive archive) => CoursePackageParser.Parse(CoursePackageSplitter.Split(archive).Packages.Single());

    private static PendingCourseDto ToPending(CourseImportDto import, List<CourseListItemDto> courses) => new()
    {
        Import = import,
        Exists = courses.Any(x => x.Slug == import.Slug),
        IsNewCategory = import.Report.Category.Length > 0 && !courses.Any(x => x.Category == import.Report.Category)
    };

    private SaveCourseDto ToSaveCourse(CourseDto course) => new()
    {
        Slug = course.Slug,
        Title = course.Title,
        Description = course.Description,
        Category = course.Category,
        DurationMinutes = course.DurationMinutes,
        CoverPath = course.CoverPath,
        FormatVersion = course.FormatVersion,
        Slides = course.Slides,
        Files = [.. course.Files.Select(x => new SaveCourseFileDto { CoursePath = x.CoursePath, OpenRead = () => courseRepository.OpenRead(x), CorrectedAt = x.CorrectedAt })]
    };
}
