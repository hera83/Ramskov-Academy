using System.Text.Json;
using web.Data.Models;
using web.Repositories.CourseImports.Dtos;

namespace web.Repositories.CourseImports.Mappers;

// Rapporten er JSON i databasen, så mapningen sker i hukommelsen og ikke som en EF-projektion.
public static class CourseImportMapper
{
    public static CourseImportDto ToDto(this CourseImport entity) => new()
    {
        Id = entity.Id,
        Slug = entity.Slug,
        HasErrors = entity.HasErrors,
        OriginalFileName = entity.OriginalFileName,
        RelativePath = entity.RelativePath,
        CreatedAt = entity.CreatedAt,
        Report = JsonSerializer.Deserialize<CourseImportReportDto>(entity.Report) ?? new CourseImportReportDto()
    };

    public static CourseImport ToEntity(this CreateCourseImportDto dto, string? relativePath, long sizeBytes) => new()
    {
        Slug = dto.Slug,
        Report = JsonSerializer.Serialize(dto.Report),
        HasErrors = dto.Report.Errors.Count > 0,
        UploadedByUserId = dto.UploadedByUserId,
        OriginalFileName = dto.OriginalFileName,
        RelativePath = relativePath,
        ContentType = "application/zip",
        SizeBytes = sizeBytes
    };
}
