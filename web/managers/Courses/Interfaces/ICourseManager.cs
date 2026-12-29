using web.Managers.Courses.Dtos;

namespace web.Managers.Courses.Interfaces;

public interface ICourseManager
{
    Task<CourseAdminOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);
    Task<List<CourseUploadResultDto>> UploadAsync(IReadOnlyList<CourseUploadDto> uploads, Guid? userId, CancellationToken cancellationToken = default);
    Task<PendingCourseDetailsDto?> GetPendingAsync(Guid importId, CancellationToken cancellationToken = default);
    Task<ImportCourseResult> ImportAsync(Guid importId, bool replaceExisting, Guid? userId, CancellationToken cancellationToken = default);
    Task<int> ImportAllNewAsync(Guid? userId, CancellationToken cancellationToken = default);
    Task<bool> DiscardAsync(Guid importId, CancellationToken cancellationToken = default);
    Task<CourseDownloadDto?> DownloadAsync(IReadOnlyCollection<string>? slugs, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string slug, Guid? userId, CancellationToken cancellationToken = default);
    Task<EditCourseDetailsResult> UpdateDetailsAsync(string slug, EditCourseDetailsDto details, Guid? userId, CancellationToken cancellationToken = default);
    Task UpgradeAllAsync(CancellationToken cancellationToken = default);
    Task CleanupAsync(CancellationToken cancellationToken = default);
}
