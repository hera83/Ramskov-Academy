using web.Repositories.Courses.Dtos;

namespace web.Repositories.Courses.Interfaces;

public interface ICourseRepository
{
    Task<List<CourseListItemDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CourseDto?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<CourseFileDto?> GetFileAsync(Guid fileId, CancellationToken cancellationToken = default);
    Task<CourseDto?> GetByFileIdAsync(Guid fileId, CancellationToken cancellationToken = default);
    string GetAbsolutePath(CourseFileDto file);
    Stream OpenRead(CourseFileDto file);
    Task<string> ReadTextAsync(CourseFileDto file, CancellationToken cancellationToken = default);
    Task<bool> CreateAsync(SaveCourseDto dto, CancellationToken cancellationToken = default);
    Task<bool> ReplaceAsync(SaveCourseDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string slug, CancellationToken cancellationToken = default);
    Task<bool> UpdateFilesAsync(string slug, UpdateCourseFilesDto dto, CancellationToken cancellationToken = default);
    Task<Guid?> UpdateSlidesAsync(string slug, UpdateCourseSlidesDto dto, CancellationToken cancellationToken = default);
    Task<bool> UpdateDetailsAsync(string slug, UpdateCourseDetailsDto dto, CancellationToken cancellationToken = default);
    Task<string> SaveBackupAsync(string name, Func<Stream, CancellationToken, Task> write, CancellationToken cancellationToken = default);
    Task<int> DeleteOrphanFilesAsync(CancellationToken cancellationToken = default);
}
