using System.ComponentModel.DataAnnotations;
using web.Infrastructure.Slides;

namespace web.ViewModels.CourseSlides;

public class SaveDurationCourseSlidesViewModel
{
    [Range(0, CourseFormat.MaxDurationMinutes, ErrorMessage = "Kursets varighed skal være fra {1} til {2} minutter.")]
    public int DurationMinutes { get; set; }

    public Guid Version { get; set; }
}
