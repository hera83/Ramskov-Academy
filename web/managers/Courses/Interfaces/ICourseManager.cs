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
    Task<CourseDownloadDto?> DownloadFolderAsync(string slug, string folder, CancellationToken cancellationToken = default);
    Task<CourseDocumentDto?> GetDocumentAsync(Guid fileId, CancellationToken cancellationToken = default);
    Task<AddedCourseDocumentDto> AddDocumentAsync(string slug, bool isExercise, CourseUploadDto upload, Guid? userId, CancellationToken cancellationToken = default);
    Task<SaveCourseDocumentResult> ReplaceDocumentAsync(Guid fileId, CourseUploadDto upload, Guid? userId, CancellationToken cancellationToken = default);
    Task<DeleteCourseDocumentResult> DeleteDocumentAsync(Guid fileId, Guid? userId, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string slug, Guid? userId, CancellationToken cancellationToken = default);
    Task UpgradeAllAsync(CancellationToken cancellationToken = default);
    Task CleanupAsync(CancellationToken cancellationToken = default);
}
