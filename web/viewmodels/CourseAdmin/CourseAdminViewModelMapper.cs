using web.Extensions;
using web.Managers.Courses;
using web.Managers.Courses.Dtos;
using web.Repositories.Courses.Dtos;
using web.ViewModels.CourseMaterials;
using web.ViewModels.CourseSlides;

namespace web.ViewModels.CourseAdmin;

public static class CourseAdminViewModelMapper
{
    public static IndexCourseAdminViewModel ToIndexCourseAdminViewModel(this CourseAdminOverviewDto overview, List<StatusMessageViewModel> messages) => new()
    {
        Messages = messages,
        Pending = [.. overview.Pending.Select(ToPendingCourseViewModel)],
        Courses = [.. overview.Courses.OrderBy(x => x.Title, StringComparer.CurrentCulture).Select(x => new CourseAdminListItemViewModel
        {
            Slug = x.Slug,
            Title = x.Title,
            Category = x.Category,
            SlideCount = x.SlideCount,
            Size = x.SizeBytes.ToFileSize(),
            UpdatedAt = x.UpdatedAt
        })],
        TotalSize = overview.Courses.Sum(x => x.SizeBytes).ToFileSize(),
        MaxUploadBytes = CourseLimits.MaxUploadBytes,
        MaxUploadSize = CourseLimits.MaxUploadBytes.ToFileSize(),
        NewCount = overview.Pending.Count(x => x.IsReadyAsNew),
        NewWithWarningsCount = overview.Pending.Count(x => x.IsReadyAsNew && x.Import.Report.Warnings.Count > 0)
    };

    public static DetailsCourseAdminViewModel ToDetailsCourseAdminViewModel(this PendingCourseDetailsDto details)
    {
        var report = details.Pending.Import.Report;
        return new DetailsCourseAdminViewModel
        {
            Course = details.Pending.ToPendingCourseViewModel(),
            Errors = report.Errors,
            Warnings = report.Warnings,
            Category = report.Category,
            IsNewCategory = details.Pending.IsNewCategory,
            DurationMinutes = report.DurationMinutes,
            PlannedBreakMinutes = Math.Max(0, report.DurationMinutes - report.PlannedSlideMinutes),
            SlideCount = report.SlideCount,
            AssetCount = report.AssetCount,
            StudentFileCount = report.StudentFileCount,
            InstructorFileCount = report.InstructorFileCount,
            ConvertedCount = report.ConvertedCount,
            IsUpgraded = report.IsUpgraded,
            Changes = details.Changes is null ? null : new CourseChangesViewModel
            {
                Added = details.Changes.Added,
                Changed = details.Changes.Changed,
                Removed = details.Changes.Removed,
                LostSlidesCorrectedAt = details.Changes.LostSlidesCorrectedAt,
                LostDetailsCorrectedAt = details.Changes.LostDetailsCorrectedAt,
                LostDocuments = [.. details.Changes.LostDocuments.OrderBy(x => x.CoursePath, StringComparer.Ordinal)
                    .Select(x => new LostDocumentViewModel { Id = x.Id, Path = x.CoursePath, CorrectedAt = x.CorrectedAt!.Value })]
            }
        };
    }

    /// <param name="course">Kurset.</param>
    /// <param name="assetUrl">Adressen, hvor et billede vises.</param>
    public static EditCourseAdminViewModel ToEditCourseAdminViewModel(this CourseDto course, Func<Guid, string?> assetUrl) => new()
    {
        Title = course.Title,
        Description = course.Description,
        Category = course.Category,
        DurationMinutes = course.DurationMinutes,
        CoverPath = course.CoverPath,
        Version = course.DetailsVersion,
        SlideMinutes = course.Slides.Sum(x => x.Minutes ?? 0),
        Images = [.. course.ToAssetCourseSlidesViewModels(assetUrl).Where(x => !x.IsVideo)]
    };

    public static EditCourseDetailsDto ToEditCourseDetailsDto(this EditCourseAdminViewModel model) => new()
    {
        Version = model.Version,
        Title = model.Title,
        Description = model.Description ?? string.Empty,
        Category = model.Category,
        DurationMinutes = model.DurationMinutes!.Value,
        CoverPath = model.CoverPath,
        NewCover = model.Cover?.ToCourseUploadDto()
    };

    public static List<StatusMessageViewModel> ToStatusMessages(this List<CourseUploadResultDto> results)
    {
        List<StatusMessageViewModel> messages = [.. results.Where(x => x.Error is not null)
            .Select(x => new StatusMessageViewModel { Kind = "error", Text = $"{x.FileName}: {x.Error}" })];
        messages.AddRange(results.Where(x => x.SkippedFiles.Count > 0).Select(x => new StatusMessageViewModel
        {
            Kind = "warn",
            Text = $"{x.FileName}: {x.SkippedFiles.Count} filer uden for en kursusmappe er sprunget over, fx {x.SkippedFiles[0]}."
        }));

        var (count, failed) = (results.Sum(x => x.CourseCount), results.Sum(x => x.CoursesWithErrors));
        if (count > 0)
        {
            messages.Add(new StatusMessageViewModel
            {
                Kind = failed > 0 ? "warn" : "good",
                Text = $"{Courses(count)} uploadet og kontrolleret{(failed > 0 ? $", heraf {failed} med fejl" : string.Empty)}. Godkend herunder."
            });
        }

        return messages;
    }

    public static string Courses(int count) => count == 1 ? "1 kursus er" : $"{count} kurser er";

    private static PendingCourseViewModel ToPendingCourseViewModel(this PendingCourseDto pending) => new()
    {
        Id = pending.Import.Id,
        Slug = pending.Import.Slug,
        Title = pending.Import.Report.Title,
        FileName = pending.Import.OriginalFileName,
        UploadedAt = pending.Import.CreatedAt,
        Exists = pending.Exists,
        ErrorCount = pending.Import.Report.Errors.Count,
        WarningCount = pending.Import.Report.Warnings.Count,
        CanImport = pending.IsReadyAsNew
    };
}
