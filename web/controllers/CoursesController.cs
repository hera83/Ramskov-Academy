using Microsoft.AspNetCore.Mvc;
using web.Data.Models;
using web.Infrastructure.Slides;
using web.Repositories.Courses.Interfaces;
using web.ViewModels.Courses;

namespace web.Controllers;

public class CoursesController(ICourseRepository courseRepository) : Controller
{
    /// <param name="id">Kursets ID, fx ai-basiskursus.</param>
    [HttpGet]
    public async Task<IActionResult> Details(string id, CancellationToken cancellationToken)
    {
        var course = await courseRepository.GetBySlugAsync(id, cancellationToken);
        return course is null ? NotFound() : View(course.ToDetailsCoursesViewModel());
    }

    /// <summary>Et billede eller en video til visning på siden. Alle andre filer hentes som download.</summary>
    [HttpGet]
    public async Task<IActionResult> Asset(Guid id, CancellationToken cancellationToken)
    {
        var file = await courseRepository.GetFileAsync(id, cancellationToken);
        if (file is null || file.Kind != CourseFileKind.Asset || !CourseFormat.IsMedia(file.CoursePath))
        {
            return NotFound();
        }

        // En fil får et nyt id, når kurset erstattes, så browseren kan gemme den længe uden at vise en gammel.
        Response.Headers.CacheControl = "private, max-age=31536000, immutable";
        return PhysicalFile(courseRepository.GetAbsolutePath(file), CourseFormat.ContentType(file.CoursePath), enableRangeProcessing: true);
    }
}
