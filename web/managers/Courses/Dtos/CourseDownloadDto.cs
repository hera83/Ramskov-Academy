namespace web.Managers.Courses.Dtos;

public class CourseDownloadDto
{
    public string FileName { get; set; } = string.Empty;

    /// <summary>ZIP-filen. Den midlertidige fil forsvinder, når strømmen lukkes.</summary>
    public required Stream Content { get; set; }
}
