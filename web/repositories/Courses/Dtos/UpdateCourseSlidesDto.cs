namespace web.Repositories.Courses.Dtos;

/// <summary>Alle kursets slides, som de skal være bagefter. Et slide uden id er nyt, og et, der mangler, bliver slettet.</summary>
public class UpdateCourseSlidesDto
{
    /// <summary>Den udgave af slidene, som ændringen er lavet ud fra.</summary>
    public Guid Version { get; set; }

    public int DurationMinutes { get; set; }

    /// <summary>I den rækkefølge, de vises. Number bliver sat ud fra den.</summary>
    public List<CourseSlideDto> Slides { get; set; } = [];
}
