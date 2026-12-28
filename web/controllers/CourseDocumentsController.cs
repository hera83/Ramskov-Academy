using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using web.Infrastructure.Authentication;
using web.Infrastructure.Files;
using web.Managers.Courses;
using web.Managers.Courses.Dtos;
using web.Managers.Courses.Interfaces;
using web.Repositories.Courses.Interfaces;
using web.ViewModels.CourseDocuments;

namespace web.Controllers;

/// <summary>Erstat, upload og slet ét dokument i et kursus.</summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class CourseDocumentsController(ICourseRepository courseRepository, ICourseManager courseManager) : Controller
{
    /// <summary>Beskeden, som kursussiden viser efter en ændring.</summary>
    public const string MessageKey = "CourseDocuments.Message";

    /// <param name="id">Kursets ID, fx ai-basiskursus.</param>
    [HttpGet]
    public async Task<IActionResult> Create(string id, CancellationToken cancellationToken)
    {
        var course = await courseRepository.GetBySlugAsync(id, cancellationToken);
        return course is null ? NotFound() : View(new CreateCourseDocumentsViewModel().WithCourse(course));
    }

    [HttpPost]
    [UploadSizeFilter(CourseLimits.MaxDocumentBytes)]
    public async Task<IActionResult> Create(string id, CreateCourseDocumentsViewModel model, CancellationToken cancellationToken)
    {
        var course = await courseRepository.GetBySlugAsync(id, cancellationToken);
        if (course is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(model.WithCourse(course));
        }

        var added = await courseManager.AddDocumentAsync(id, model.IsExercise, model.File!.ToCourseUploadDto(), UserId, cancellationToken);
        switch (added.Result)
        {
            case SaveCourseDocumentResult.Success:
                return RedirectToCourse(id, $"{added.File!.OriginalFileName} er uploadet.");
            case SaveCourseDocumentResult.NotFound:
                return NotFound();
            default:
                ModelState.AddModelError(nameof(model.File), added.Result.ToErrorText(added.File?.OriginalFileName ?? string.Empty));
                model.ExistingId = added.File?.Id;
                return View(model.WithCourse(course));
        }
    }

    /// <param name="id">Dokumentets id.</param>
    [HttpGet]
    public async Task<IActionResult> Replace(Guid id, CancellationToken cancellationToken)
    {
        var document = await courseManager.GetDocumentAsync(id, cancellationToken);
        return document is null ? NotFound() : View(document.ToReplaceCourseDocumentsViewModel());
    }

    [HttpPost]
    [UploadSizeFilter(CourseLimits.MaxDocumentBytes)]
    public async Task<IActionResult> Replace(Guid id, ReplaceCourseDocumentsViewModel model, CancellationToken cancellationToken)
    {
        var document = await courseManager.GetDocumentAsync(id, cancellationToken);
        if (document is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(document.ToReplaceCourseDocumentsViewModel());
        }

        var result = await courseManager.ReplaceDocumentAsync(id, model.File!.ToCourseUploadDto(), UserId, cancellationToken);
        switch (result)
        {
            case SaveCourseDocumentResult.Success:
                return RedirectToCourse(document.CourseSlug, $"{document.File.OriginalFileName} er erstattet.");
            case SaveCourseDocumentResult.NotFound:
                return NotFound();
            default:
                ModelState.AddModelError(nameof(model.File), result.ToErrorText(document.File.OriginalFileName));
                return View(document.ToReplaceCourseDocumentsViewModel());
        }
    }

    /// <summary>Spørger, før dokumentet slettes.</summary>
    [HttpGet]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var document = await courseManager.GetDocumentAsync(id, cancellationToken);
        return document is not { CanDelete: true } ? NotFound() : View(document.ToCourseDocumentViewModel());
    }

    [HttpPost]
    [ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed(Guid id, CancellationToken cancellationToken)
    {
        var document = await courseManager.GetDocumentAsync(id, cancellationToken);
        return document is not null && await courseManager.DeleteDocumentAsync(id, UserId, cancellationToken) == DeleteCourseDocumentResult.Success
            ? RedirectToCourse(document.CourseSlug, $"{document.File.OriginalFileName} er slettet.")
            : NotFound();
    }

    private Guid? UserId => UserPrincipalFactory.GetUserId(User);

    private RedirectToActionResult RedirectToCourse(string slug, string message)
    {
        TempData[MessageKey] = message;
        return RedirectToAction(nameof(CoursesController.Details), "Courses", new { id = slug }, "materialer");
    }
}
