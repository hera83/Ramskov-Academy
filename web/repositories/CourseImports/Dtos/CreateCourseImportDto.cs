namespace web.Repositories.CourseImports.Dtos;

public class CreateCourseImportDto
{
    public string Slug { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public Guid? UploadedByUserId { get; set; }
    public CourseImportReportDto Report { get; set; } = new();

    /// <summary>Skriver kursets ZIP. Null for et kursus med fejl.</summary>
    public Func<Stream, CancellationToken, Task>? WriteContent { get; set; }
}
