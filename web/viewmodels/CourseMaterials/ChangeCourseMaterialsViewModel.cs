using web.ViewModels.Courses;

namespace web.ViewModels.CourseMaterials;

/// <summary>Svaret på en ændring: beskeden til brugeren og den nye liste.</summary>
public class ChangeCourseMaterialsViewModel
{
    public string Message { get; set; } = string.Empty;

    /// <summary>Filen eller mappen, som den hedder bagefter.</summary>
    public string Path { get; set; } = string.Empty;

    public MaterialsCoursesViewModel Materials { get; set; } = new();
}
