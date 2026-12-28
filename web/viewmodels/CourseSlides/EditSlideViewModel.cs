using System.ComponentModel.DataAnnotations;
using web.Infrastructure.Slides;

namespace web.ViewModels.CourseSlides;

public class EditSlideViewModel
{
    /// <summary>Null for et nyt slide.</summary>
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Alle slides skal have et navn.")]
    [StringLength(CourseFormat.MaxTitleLength, ErrorMessage = "Et slides navn må højst være {1} tegn.")]
    public string Title { get; set; } = string.Empty;

    /// <summary>Null, når indholdet ikke er ændret.</summary>
    [StringLength(CourseFormat.MaxHtmlLength, ErrorMessage = "Der er for meget indhold på et af slidene.")]
    public string? Html { get; set; }

    /// <summary>Kun til et nyt slide.</summary>
    [StringLength(CourseFormat.MaxNotesLength, ErrorMessage = "Noten må højst være {1} tegn.")]
    public string? Notes { get; set; }

    /// <summary>Kun til et nyt slide.</summary>
    [Range(0, CourseFormat.MaxSlideMinutes, ErrorMessage = "Tiden skal være fra {1} til {2} minutter.")]
    public double? Minutes { get; set; }
}
