namespace web.Repositories.CourseImports.Dtos;

public class CourseImportDto
{
    public Guid Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public bool HasErrors { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string? RelativePath { get; set; }
    public DateTime CreatedAt { get; set; }
    public CourseImportReportDto Report { get; set; } = new();
}
