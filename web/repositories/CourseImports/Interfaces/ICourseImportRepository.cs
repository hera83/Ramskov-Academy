using web.Repositories.CourseImports.Dtos;

namespace web.Repositories.CourseImports.Interfaces;

public interface ICourseImportRepository
{
    Task<List<CourseImportDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CourseImportDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Stream OpenRead(CourseImportDto import);
    Task CreateAsync(CreateCourseImportDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<int> DeleteOlderThanAsync(DateTime createdBeforeUtc, CancellationToken cancellationToken = default);
}
