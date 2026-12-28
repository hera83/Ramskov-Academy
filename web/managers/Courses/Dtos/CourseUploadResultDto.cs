namespace web.Managers.Courses.Dtos;

public class CourseUploadResultDto
{
    public string FileName { get; set; } = string.Empty;

    /// <summary>Hvorfor hele ZIP-filen blev afvist, eller null.</summary>
    public string? Error { get; set; }

    public int CourseCount { get; set; }
    public int CoursesWithErrors { get; set; }

    /// <summary>Filer uden for en kursusmappe. De er sprunget over.</summary>
    public List<string> SkippedFiles { get; set; } = [];
}
