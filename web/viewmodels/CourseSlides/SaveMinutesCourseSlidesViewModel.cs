using System.ComponentModel.DataAnnotations;
using web.Infrastructure.Slides;

namespace web.ViewModels.CourseSlides;

public class SaveMinutesCourseSlidesViewModel
{
    public Guid SlideId { get; set; }

    /// <summary>Null fjerner tiden.</summary>
    [Range(0, CourseFormat.MaxSlideMinutes, ErrorMessage = "Tiden skal være fra {1} til {2} minutter.")]
    public double? Minutes { get; set; }

    public Guid Version { get; set; }
}
