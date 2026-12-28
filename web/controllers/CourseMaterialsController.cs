using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using web.Infrastructure.Authentication;
using web.Infrastructure.Files;
using web.Infrastructure.Slides;
using web.Managers.CourseMaterials.Dtos;
using web.Managers.CourseMaterials.Interfaces;
using web.Managers.Courses;
using web.Repositories.Courses.Interfaces;
using web.ViewModels.CourseMaterials;

namespace web.Controllers;

/// <summary>Ændringer i kursets filer og mapper. Svarer med JSON til materials.js, så panelet bliver stående. Fejl er ProblemDetails.</summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class CourseMaterialsController(ICourseMaterialManager materialManager, ICourseRepository courseRepository) : Controller
{
    /// <param name="id">Kursets ID, fx ai-basiskursus.</param>
    [HttpPost]
    [UploadSizeFilter(CourseLimits.MaxDocumentBytes)]
    public async Task<IActionResult> Upload(string id, string folder, IFormFile file, UploadConflict conflict, CancellationToken cancellationToken) =>
        ModelState.IsValid
            ? await AnswerAsync(id, await materialManager.UploadAsync(id, folder, file.ToCourseUploadDto(), conflict, UserId, cancellationToken),
                x => x.IsConverted ? $"{file.FileName} er lavet om til {CourseFormat.NameOf(x.Path)}." : $"{CourseFormat.NameOf(x.Path)} er uploadet.", cancellationToken)
            : Invalid();

    [HttpPost]
    [UploadSizeFilter(CourseLimits.MaxDocumentBytes)]
    public async Task<IActionResult> Replace(string id, string path, IFormFile file, CancellationToken cancellationToken) =>
        ModelState.IsValid
            ? await AnswerAsync(id, await materialManager.ReplaceAsync(id, path, file.ToCourseUploadDto(), UserId, cancellationToken),
                x => $"{CourseFormat.NameOf(x.Path)} er erstattet.", cancellationToken)
            : Invalid();

    [HttpPost]
    public async Task<IActionResult> CreateFolder(string id, string folder, string name, CancellationToken cancellationToken) =>
        ModelState.IsValid
            ? await AnswerAsync(id, await materialManager.CreateFolderAsync(id, folder, name, UserId, cancellationToken),
                x => $"Mappen {CourseFormat.NameOf(x.Path)} er oprettet.", cancellationToken)
            : Invalid();

    [HttpPost]
    public async Task<IActionResult> Rename(string id, string path, string name, CancellationToken cancellationToken) =>
        ModelState.IsValid
            ? await AnswerAsync(id, await materialManager.RenameAsync(id, path, name, UserId, cancellationToken),
                x => $"{CourseFormat.NameOf(path)} hedder nu {CourseFormat.NameOf(x.Path)}.", cancellationToken)
            : Invalid();

    [HttpPost]
    public async Task<IActionResult> Move(string id, List<string> paths, string folder, CancellationToken cancellationToken) =>
        ModelState.IsValid
            ? await AnswerAsync(id, await materialManager.MoveAsync(id, paths, folder, UserId, cancellationToken),
                _ => $"{Describe(paths)} er flyttet.", cancellationToken)
            : Invalid();

    [HttpPost]
    public async Task<IActionResult> Delete(string id, List<string> paths, CancellationToken cancellationToken) =>
        ModelState.IsValid
            ? await AnswerAsync(id, await materialManager.DeleteAsync(id, paths, UserId, cancellationToken),
                _ => $"{Describe(paths)} er slettet.", cancellationToken)
            : Invalid();

    /// <summary>Gemmer teksten i et Markdown-dokument.</summary>
    /// <param name="id">Dokumentets id.</param>
    [HttpPost]
    public async Task<IActionResult> Save(Guid id, SaveCourseMaterialsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Invalid();
        }

        var change = await materialManager.SaveTextAsync(id, model.Text ?? string.Empty, model.Version, UserId, cancellationToken);
        return change.Result switch
        {
            CourseMaterialResult.Success => RedirectToAction(nameof(CoursesController.Document), "Courses", new { id }),
            CourseMaterialResult.Changed => Problem("En anden har rettet dokumentet i mellemtiden. Kopiér din tekst, og åbn dokumentet igen.", statusCode: StatusCodes.Status409Conflict),
            _ => Failed(change)
        };
    }

    private Guid? UserId => UserPrincipalFactory.GetUserId(User);

    private static string Describe(List<string> paths) => paths.Count == 1 ? CourseFormat.NameOf(paths[0]) : $"{paths.Count} elementer";

    private async Task<IActionResult> AnswerAsync(string slug, ChangedMaterialDto change, Func<ChangedMaterialDto, string> message, CancellationToken cancellationToken) =>
        change.Result == CourseMaterialResult.Success && await courseRepository.GetBySlugAsync(slug, cancellationToken) is { } course
            ? Json(change.ToChangeCourseMaterialsViewModel(course, message(change)))
            : Failed(change);

    private ObjectResult Failed(ChangedMaterialDto change) => Problem(change.ToErrorText(), statusCode: change.Result switch
    {
        CourseMaterialResult.NotFound => StatusCodes.Status404NotFound,
        CourseMaterialResult.AlreadyExists or CourseMaterialResult.Changed => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status400BadRequest
    }, title: change.Result.ToString());

    private ObjectResult Invalid() => Problem("Der mangler noget i det, der blev sendt. Genindlæs siden, og prøv igen.", statusCode: StatusCodes.Status400BadRequest);
}
