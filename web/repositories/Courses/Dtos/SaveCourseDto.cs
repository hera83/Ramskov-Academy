namespace web.Repositories.Courses.Dtos;

/// <summary>Et helt kursus, som skal oprettes eller erstatte et eksisterende med samme Slug.</summary>
public class SaveCourseDto
{
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public string? CoverPath { get; set; }
    public List<CourseSlideDto> Slides { get; set; } = [];
    public List<SaveCourseFileDto> Files { get; set; } = [];
}
