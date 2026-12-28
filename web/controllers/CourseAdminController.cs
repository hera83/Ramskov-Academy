using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using web.Infrastructure.Authentication;
using web.Infrastructure.Files;
using web.Infrastructure.Slides;
using web.Managers.Courses;
using web.Managers.Courses.Dtos;
using web.Managers.Courses.Interfaces;
using web.ViewModels.CourseAdmin;
using web.ViewModels.CourseDocuments;

namespace web.Controllers;

[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class CourseAdminController(ICourseManager courseManager) : Controller
{
    private const string MessagesKey = "CourseAdmin.Messages";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var overview = await courseManager.GetOverviewAsync(cancellationToken);
        return View(overview.ToIndexCourseAdminViewModel(ReadMessages()));
    }

    [HttpPost]
    [UploadSizeFilter(CourseLimits.MaxUploadBytes)]
    public async Task<IActionResult> Upload(List<IFormFile> files, CancellationToken cancellationToken)
    {
        if (files.Count == 0)
        {
            return RedirectToIndex("error", "Vælg mindst én ZIP-fil.");
        }

        var results = await courseManager.UploadAsync([.. files.Select(x => x.ToCourseUploadDto())], UserId, cancellationToken);
        return RedirectToIndex(results.ToStatusMessages());
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var details = await courseManager.GetPendingAsync(id, cancellationToken);
        return details is null
            ? RedirectToIndex("warn", "Uploaden venter ikke længere. Den er importeret, kasseret, udløbet eller afløst af en nyere.")
            : View(details.ToDetailsCourseAdminViewModel());
    }

    [HttpPost]
    public Task<IActionResult> Import(Guid id, CancellationToken cancellationToken) => ImportAsync(id, replaceExisting: false, cancellationToken);

    [HttpPost]
    public Task<IActionResult> Replace(Guid id, CancellationToken cancellationToken) => ImportAsync(id, replaceExisting: true, cancellationToken);

    [HttpPost]
    public async Task<IActionResult> ImportAllNew(CancellationToken cancellationToken)
    {
        var count = await courseManager.ImportAllNewAsync(UserId, cancellationToken);
        return RedirectToIndex(count > 0 ? "good" : "warn", $"{CourseAdminViewModelMapper.Courses(count)} importeret.");
    }

    [HttpPost]
    public async Task<IActionResult> Discard(Guid id, CancellationToken cancellationToken)
    {
        await courseManager.DiscardAsync(id, cancellationToken);
        return RedirectToIndex("good", "Uploaden er kasseret.");
    }

    [HttpGet]
    public async Task<IActionResult> Download(List<string> courses, bool all, CancellationToken cancellationToken)
    {
        var download = await courseManager.DownloadAsync(all ? null : courses, cancellationToken);
        return download is null
            ? RedirectToIndex("warn", "Vælg mindst ét kursus, der skal downloades.")
            : File(download.Content, "application/zip", download.FileName);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken) =>
        await courseManager.DeleteAsync(id, UserId, cancellationToken) ? RedirectToIndex("good", $"Kurset {id} er slettet.") : NotFound();

    [HttpGet]
    public IActionResult Instructions() => File(CourseInstructions.OpenRead(), "text/markdown; charset=utf-8", CourseInstructions.FileName);

    private Guid? UserId => UserPrincipalFactory.GetUserId(User);

    private async Task<IActionResult> ImportAsync(Guid id, bool replaceExisting, CancellationToken cancellationToken) =>
        await courseManager.ImportAsync(id, replaceExisting, UserId, cancellationToken) switch
        {
            ImportCourseResult.Success => RedirectToIndex("good", replaceExisting ? "Kurset er erstattet." : "Kurset er importeret."),
            ImportCourseResult.NotFound => RedirectToIndex("warn", "Uploaden venter ikke længere. Den er importeret, kasseret, udløbet eller afløst af en nyere."),
            // Situationen er en anden, end da siden blev vist. Rapporten viser, hvad der gælder nu.
            _ => RedirectToAction(nameof(Details), new { id })
        };

    private RedirectToActionResult RedirectToIndex(string kind, string text) => RedirectToIndex([new StatusMessageViewModel { Kind = kind, Text = text }]);

    // Beskederne ligger i en cookie, så der er plads til de første ti.
    private RedirectToActionResult RedirectToIndex(List<StatusMessageViewModel> messages)
    {
        TempData[MessagesKey] = JsonSerializer.Serialize(messages.TakeLast(10));
        return RedirectToAction(nameof(Index));
    }

    private List<StatusMessageViewModel> ReadMessages() =>
        TempData[MessagesKey] is string json ? JsonSerializer.Deserialize<List<StatusMessageViewModel>>(json) ?? [] : [];
}
