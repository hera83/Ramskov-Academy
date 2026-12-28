using System.ComponentModel.DataAnnotations;
using web.Infrastructure.Slides;

namespace web.ViewModels.CourseSlides;

public class SaveNotesCourseSlidesViewModel
{
    public Guid SlideId { get; set; }

    [StringLength(CourseFormat.MaxNotesLength, ErrorMessage = "Noten må højst være {1} tegn.")]
    public string? Notes { get; set; }

    public Guid Version { get; set; }
}
