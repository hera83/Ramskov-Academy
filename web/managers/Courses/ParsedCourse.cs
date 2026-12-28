using web.Repositories.CourseImports.Dtos;
using web.Repositories.Courses.Dtos;

namespace web.Managers.Courses;

/// <summary>Et kontrolleret kursus. Course må kun bruges, når rapporten ikke har fejl.</summary>
public class ParsedCourse
{
    public CourseImportReportDto Report { get; set; } = new();
    public SaveCourseDto Course { get; set; } = new();
}
