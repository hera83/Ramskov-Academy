using web.Repositories.CourseImports.Dtos;

namespace web.Managers.Courses.Dtos;

public class PendingCourseDto
{
    public CourseImportDto Import { get; set; } = new();
    public bool Exists { get; set; }
    public bool IsNewCategory { get; set; }

    /// <summary>Kan importeres sammen med de andre nye: uden fejl og findes ikke i forvejen.</summary>
    public bool IsReadyAsNew => !Import.HasErrors && !Exists;
}
