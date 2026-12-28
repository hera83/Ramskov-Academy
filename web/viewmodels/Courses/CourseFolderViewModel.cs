namespace web.ViewModels.Courses;

/// <summary>En øvelsesmappe med arbejdsfiler, som hentes samlet som ZIP.</summary>
public class CourseFolderViewModel
{
    public string Path { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Size { get; set; } = string.Empty;

    /// <summary>Filerne. FileName er stien i mappen, fx .vscode/extensions.json.</summary>
    public List<CourseFileViewModel> Files { get; set; } = [];
}
