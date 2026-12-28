using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.CourseMaterials;

public class SaveCourseMaterialsViewModel
{
    public string? Text { get; set; }

    [Required(ErrorMessage = "Dokumentets udgave mangler.")]
    public string Version { get; set; } = string.Empty;
}
