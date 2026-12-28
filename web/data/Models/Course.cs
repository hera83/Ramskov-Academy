namespace web.Data.Models;

public class Course : EntityBase
{
    /// <summary>Kursets ID fra course.json = kursusmappens navn. Ændres aldrig.</summary>
    public string Slug { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }

    /// <summary>Forsidens sti i kurset, fx assets/cover.jpg.</summary>
    public string? CoverPath { get; set; }

    public List<CourseSlide> Slides { get; set; } = [];
    public List<CourseFile> Files { get; set; } = [];
}
