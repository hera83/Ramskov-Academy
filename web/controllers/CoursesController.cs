using Microsoft.AspNetCore.Mvc;
using web.Infrastructure.Authentication;
using web.Infrastructure.Slides;
using web.Managers.CourseMaterials.Interfaces;
using web.Repositories.Courses.Interfaces;
using web.ViewModels.Courses;

namespace web.Controllers;

public class CoursesController(ICourseRepository courseRepository, ICourseMaterialManager materialManager) : Controller
{
    /// <param name="id">Kursets ID, fx ai-basiskursus.</param>
    [HttpGet]
    public async Task<IActionResult> Details(string id, CancellationToken cancellationToken)
    {
        var course = await courseRepository.GetBySlugAsync(id, cancellationToken);
        return course is null
            ? NotFound()
            : View(course.ToDetailsCoursesViewModel(fileId => Url.Action(nameof(Asset), new { id = fileId })));
    }

    /// <summary>Et billede eller en video til visning på siden. Alle andre filer hentes med Download.</summary>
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

    [HttpGet]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var file = await courseRepository.GetFileAsync(id, cancellationToken);
        // Et dokument kan blive erstattet, så browseren skal altid spørge, om det er ændret.
        Response.Headers.CacheControl = "private, no-cache";
        return file is null
            ? NotFound()
            : PhysicalFile(courseRepository.GetAbsolutePath(file), file.ContentType, file.OriginalFileName, enableRangeProcessing: true);
    }

    /// <param name="id">Kursets ID.</param>
    /// <param name="folder">Mappens sti, fx kursister/oevelser/arbejdsfiler.</param>
    [HttpGet]
    public async Task<IActionResult> DownloadFolder(string id, string? folder, CancellationToken cancellationToken)
    {
        var download = folder is null ? null : await materialManager.DownloadAsync(id, [folder], cancellationToken);
        return download is null ? NotFound() : File(download.Content, "application/zip", download.FileName);
    }

    /// <summary>De valgte filer og mapper som ZIP. POST, fordi der kan være mange.</summary>
    [HttpPost]
    public async Task<IActionResult> DownloadSelected(string id, List<string> paths, CancellationToken cancellationToken)
    {
        var download = await materialManager.DownloadAsync(id, paths, cancellationToken);
        return download is null ? NotFound() : File(download.Content, "application/zip", download.FileName);
    }

    /// <summary>Kursets filer og mapper som JSON til materials.js.</summary>
    [HttpGet]
    public async Task<IActionResult> Materials(string id, CancellationToken cancellationToken)
    {
        var course = await courseRepository.GetBySlugAsync(id, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return course is null ? NotFound() : Json(course.ToMaterialsCoursesViewModel());
    }

    /// <summary>Et Markdown-dokument som JSON til document.js. Kun administratorer får teksten, der kan rettes.</summary>
    [HttpGet]
    public async Task<IActionResult> Document(Guid id, CancellationToken cancellationToken)
    {
        var course = await courseRepository.GetByFileIdAsync(id, cancellationToken);
        if (course?.Files.FirstOrDefault(x => x.Id == id && CourseFormat.IsDocument(x.CoursePath) && CourseFormat.IsMarkdown(x.CoursePath)) is not { } file)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "no-store";
        return Json(file.ToDocumentCoursesViewModel(course, await courseRepository.ReadTextAsync(file, cancellationToken), User.IsInRole(UserClaimTypes.AdminRole),
            fileId => Url.Action(nameof(Asset), new { id = fileId }), fileId => Url.Action(nameof(Download), new { id = fileId })));
    }
}
