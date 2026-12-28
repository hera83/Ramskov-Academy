using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.CourseSlides;

public class SaveCourseSlidesViewModel
{
    public Guid Version { get; set; }

    /// <summary>Alle slides i den rækkefølge, de skal vises. Et slide, der mangler, bliver slettet.</summary>
    [Length(1, 500, ErrorMessage = "Et kursus skal have fra {1} til {2} slides.")]
    public List<EditSlideViewModel> Slides { get; set; } = [];
}
