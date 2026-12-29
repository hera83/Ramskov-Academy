namespace web.Managers.Courses.Dtos;

/// <summary>Kursets oplysninger fra popuppen på kursusoversigten.</summary>
public class EditCourseDetailsDto
{
    /// <summary>Den udgave (CourseDto.DetailsVersion), som brugeren har rettet i.</summary>
    public string Version { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }

    /// <summary>Et af kursets egne billeder, eller null for intet billede. Bruges ikke, når NewCover er sat.</summary>
    public string? CoverPath { get; set; }

    public CourseUploadDto? NewCover { get; set; }
}
