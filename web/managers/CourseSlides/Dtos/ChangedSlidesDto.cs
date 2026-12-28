namespace web.Managers.CourseSlides.Dtos;

/// <summary>Udfaldet af en ændring i kursets slides.</summary>
public class ChangedSlidesDto
{
    public CourseSlidesResult Result { get; set; }

    /// <summary>Slidenes nye udgave. Den skal sendes med næste ændring.</summary>
    public Guid Version { get; set; }
}
