namespace web.Repositories.Courses.Dtos;

/// <summary>Kursets oplysninger, som de skal være bagefter.</summary>
public class UpdateCourseDetailsDto
{
    /// <summary>Den udgave (CourseDto.DetailsVersion), som ændringen er lavet ud fra.</summary>
    public string Version { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }

    /// <summary>Billedets sti i kurset, eller null, når kurset ikke skal have et.</summary>
    public string? CoverPath { get; set; }

    /// <summary>Et nyt billede, der skal lægges i kurset på stien CoverPath.</summary>
    public SaveCourseFileDto? NewCover { get; set; }
}
