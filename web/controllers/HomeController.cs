using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using web.Repositories.Courses.Interfaces;
using web.ViewModels.Home;

namespace web.Controllers;

public class HomeController(ICourseRepository courseRepository) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var courses = await courseRepository.GetAllAsync(cancellationToken);
        return View(courses.ToIndexHomeViewModel());
    }

    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorHomeViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });

    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    public IActionResult Status()
    {
        // Ingen parameter: ellers læser MVC formularen fra den oprindelige request, også når den er en afvist upload.
        _ = int.TryParse(RouteData.Values["id"]?.ToString(), out var statusCode);
        return View(new StatusHomeViewModel { StatusCode = statusCode });
    }
}
