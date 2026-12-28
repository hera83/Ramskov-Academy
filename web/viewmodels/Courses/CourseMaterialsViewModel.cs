namespace web.ViewModels.Courses;

/// <summary>Det, der kan hentes fra et kursus.</summary>
public class CourseMaterialsViewModel
{
    public string Slug { get; set; } = string.Empty;
    public List<CourseFileViewModel> StudentFiles { get; set; } = [];
    public List<CourseFolderViewModel> ExerciseFolders { get; set; } = [];

    /// <summary>Instruktørguiden. Den har løsningsforslag og må ikke deles ud.</summary>
    public List<CourseFileViewModel> InstructorFiles { get; set; } = [];

    public List<CourseFileViewModel> OtherFiles { get; set; } = [];
}
