using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using web.Infrastructure.Slides;
using web.ViewModels.CourseSlides;

namespace web.ViewModels.CourseAdmin;

/// <summary>Kursets oplysninger til og fra popuppen på kursusoversigten (course-details.js).</summary>
public class EditCourseAdminViewModel
{
    [Required(ErrorMessage = "Skriv en titel.")]
    [StringLength(CourseFormat.MaxTitleLength, ErrorMessage = "Titlen må højst være {1} tegn.")]
    [Display(Name = "Titel")]
    public string Title { get; set; } = string.Empty;

    [StringLength(CourseFormat.MaxDescriptionLength, ErrorMessage = "Beskrivelsen må højst være {1} tegn.")]
    [Display(Name = "Beskrivelse")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Vælg eller skriv en kategori.")]
    [StringLength(CourseFormat.MaxCategoryLength, ErrorMessage = "Kategorien må højst være {1} tegn.")]
    [Display(Name = "Kategori")]
    public string Category { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv kursets samlede længde i minutter.")]
    [Range(0, CourseFormat.MaxDurationMinutes, ErrorMessage = "Kursets samlede længde skal være fra {1} til {2} minutter.")]
    [Display(Name = "Samlet længde i minutter")]
    public int? DurationMinutes { get; set; }

    /// <summary>Billedets sti i kurset, eller tom for intet billede.</summary>
    public string? CoverPath { get; set; }

    /// <summary>Et nyt billede. Bruges i stedet for CoverPath.</summary>
    [JsonIgnore]
    public IFormFile? Cover { get; set; }

    /// <summary>Den udgave af oplysningerne, som popuppen viser.</summary>
    [Required(ErrorMessage = "Genindlæs siden, og prøv igen.")]
    public string Version { get; set; } = string.Empty;

    /// <summary>Slidernes tider lagt sammen. Vises kun.</summary>
    public double SlideMinutes { get; set; }

    /// <summary>Kursets billeder, som kan vælges. Vises kun.</summary>
    public List<AssetCourseSlidesViewModel> Images { get; set; } = [];
}
