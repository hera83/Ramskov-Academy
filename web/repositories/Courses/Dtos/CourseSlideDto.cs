namespace web.Repositories.Courses.Dtos;

public class CourseSlideDto
{
    public int Number { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Html { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;

    /// <summary>Den planlagte tid, eller null.</summary>
    public double? Minutes { get; set; }
}
