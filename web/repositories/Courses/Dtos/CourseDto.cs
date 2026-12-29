namespace web.Repositories.Courses.Dtos;

public class CourseDto
{
    public Guid Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public string? CoverPath { get; set; }
    public int FormatVersion { get; set; }
    public Guid SlidesVersion { get; set; }
    public DateTime? SlidesCorrectedAt { get; set; }

    /// <summary>En ny værdi, når titel, beskrivelse, kategori, varighed eller billede er ændret. Så opdages det, når to retter samtidig.</summary>
    public string DetailsVersion { get; set; } = string.Empty;

    public DateTime? DetailsCorrectedAt { get; set; }
    public List<string> Folders { get; set; } = [];
    public List<CourseSlideDto> Slides { get; set; } = [];
    public List<CourseFileDto> Files { get; set; } = [];
}
