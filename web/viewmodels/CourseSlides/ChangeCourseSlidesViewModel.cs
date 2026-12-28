namespace web.ViewModels.CourseSlides;

/// <summary>Svaret på en ændring.</summary>
public class ChangeCourseSlidesViewModel
{
    /// <summary>Slidenes nye udgave. Den skal sendes med næste ændring.</summary>
    public Guid Version { get; set; }
}
