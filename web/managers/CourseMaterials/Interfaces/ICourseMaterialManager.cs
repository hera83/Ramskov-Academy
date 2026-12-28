using web.Managers.CourseMaterials.Dtos;
using web.Managers.Courses.Dtos;

namespace web.Managers.CourseMaterials.Interfaces;

public interface ICourseMaterialManager
{
    Task<CourseDownloadDto?> DownloadAsync(string slug, IReadOnlyCollection<string> paths, CancellationToken cancellationToken = default);
    Task<ChangedMaterialDto> UploadAsync(string slug, string folder, CourseUploadDto upload, UploadConflict conflict, Guid? userId, CancellationToken cancellationToken = default);
    Task<ChangedMaterialDto> ReplaceAsync(string slug, string path, CourseUploadDto upload, Guid? userId, CancellationToken cancellationToken = default);
    Task<ChangedMaterialDto> SaveTextAsync(Guid fileId, string text, string version, Guid? userId, CancellationToken cancellationToken = default);
    Task<ChangedMaterialDto> CreateFolderAsync(string slug, string parent, string name, Guid? userId, CancellationToken cancellationToken = default);
    Task<ChangedMaterialDto> RenameAsync(string slug, string path, string name, Guid? userId, CancellationToken cancellationToken = default);
    Task<ChangedMaterialDto> MoveAsync(string slug, IReadOnlyCollection<string> paths, string folder, Guid? userId, CancellationToken cancellationToken = default);
    Task<ChangedMaterialDto> DeleteAsync(string slug, IReadOnlyCollection<string> paths, Guid? userId, CancellationToken cancellationToken = default);
}
