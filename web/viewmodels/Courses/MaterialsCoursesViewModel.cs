namespace web.ViewModels.Courses;

/// <summary>Kursets dokumenter og mapper som JSON til materials.js.</summary>
public class MaterialsCoursesViewModel
{
    /// <summary>Mappernes stier, fx kursister/oevelser. Mapperne kursister og underviser er der altid og står ikke her.</summary>
    public List<string> Folders { get; set; } = [];

    public List<MaterialFileViewModel> Files { get; set; } = [];
}
