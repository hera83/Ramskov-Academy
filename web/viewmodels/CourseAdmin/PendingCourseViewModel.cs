namespace web.ViewModels.CourseAdmin;

public class PendingCourseViewModel
{
    public Guid Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
    public bool Exists { get; set; }
    public int ErrorCount { get; set; }
    public int WarningCount { get; set; }
    public bool CanImport { get; set; }
}
