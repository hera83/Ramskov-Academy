namespace web.Repositories.Courses.Dtos;

public class CourseListItemDto
{
    public Guid Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public int FormatVersion { get; set; }
    public Guid? CoverFileId { get; set; }
    public int SlideCount { get; set; }
    public long SizeBytes { get; set; }
    public DateTime UpdatedAt { get; set; }
}
