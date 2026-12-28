using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using web.Infrastructure.Authentication;
using web.Infrastructure.Files;
using web.Managers.Courses;
using web.Managers.CourseSlides.Dtos;
using web.Managers.CourseSlides.Interfaces;
using web.Repositories.Courses.Interfaces;
using web.ViewModels.CourseMaterials;
using web.ViewModels.CourseSlides;

namespace web.Controllers;

/// <summary>Rettelser af slides, noter og tider på kursussiden. Tager og svarer med JSON. Fejl er ProblemDetails.</summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class CourseSlidesController(ICourseSlideManager slideManager, ICourseRepository courseRepository) : Controller
{
    /// <param name="id">Kursets ID, fx ai-basiskursus.</param>
    [HttpPost]
    public async Task<IActionResult> SaveNotes(string id, [FromBody] SaveNotesCourseSlidesViewModel model, CancellationToken cancellationToken) =>
        ModelState.IsValid
            ? Answer(await slideManager.SaveNotesAsync(id, model.SlideId, model.Notes ?? string.Empty, model.Version, UserId, cancellationToken))
            : Invalid();

    [HttpPost]
    public async Task<IActionResult> SaveMinutes(string id, [FromBody] SaveMinutesCourseSlidesViewModel model, CancellationToken cancellationToken) =>
        ModelState.IsValid
            ? Answer(await slideManager.SaveMinutesAsync(id, model.SlideId, model.Minutes, model.Version, UserId, cancellationToken))
            : Invalid();

    [HttpPost]
    public async Task<IActionResult> SaveDuration(string id, [FromBody] SaveDurationCourseSlidesViewModel model, CancellationToken cancellationToken) =>
        ModelState.IsValid
            ? Answer(await slideManager.SaveDurationAsync(id, model.DurationMinutes, model.Version, UserId, cancellationToken))
            : Invalid();

    /// <summary>Gemmer alle slides fra editoren i én ændring.</summary>
    [HttpPost]
    public async Task<IActionResult> Save(string id, [FromBody] SaveCourseSlidesViewModel model, CancellationToken cancellationToken) =>
        ModelState.IsValid
            ? Answer(await slideManager.SaveAllAsync(id, model.ToEditSlideDtos(), model.Version, UserId, cancellationToken))
            : Invalid();

    /// <summary>Billeder og video, som kan sættes ind.</summary>
    [HttpGet]
    public async Task<IActionResult> Assets(string id, CancellationToken cancellationToken) =>
        await courseRepository.GetBySlugAsync(id, cancellationToken) is { } course
            ? Json(course.ToAssetCourseSlidesViewModels(AssetUrl))
            : Failed(CourseSlidesResult.NotFound);

    [HttpPost]
    [UploadSizeFilter(CourseLimits.MaxDocumentBytes)]
    public async Task<IActionResult> AddAsset(string id, IFormFile file, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Invalid();
        }

        var added = await slideManager.AddAssetAsync(id, file.ToCourseUploadDto(), UserId, cancellationToken);
        return added.Result == CourseSlidesResult.Success
            ? Json(CourseSlidesViewModelMapper.ToAssetCourseSlidesViewModel(added.Path, AssetUrl(added.FileId)))
            : Failed(added.Result);
    }

    private string? AssetUrl(Guid fileId) => Url.Action(nameof(CoursesController.Asset), "Courses", new { id = fileId });

    private Guid? UserId => UserPrincipalFactory.GetUserId(User);

    private IActionResult Answer(ChangedSlidesDto change) =>
        change.Result == CourseSlidesResult.Success ? Json(change.ToChangeCourseSlidesViewModel()) : Failed(change.Result);

    private ObjectResult Failed(CourseSlidesResult result) => result switch
    {
        CourseSlidesResult.NotFound => Problem("Kurset eller slidet findes ikke længere.", statusCode: StatusCodes.Status404NotFound),
        CourseSlidesResult.Changed => Problem("En anden har ændret kurset i mellemtiden.", statusCode: StatusCodes.Status409Conflict),
        CourseSlidesResult.InvalidFile => Problem("Filen er ødelagt eller kan ikke vises på et slide. Brug PNG, JPG, WebP, GIF, MP4 eller WebM.", statusCode: StatusCodes.Status400BadRequest),
        CourseSlidesResult.TooLarge => Problem($"Filen må højst fylde {CourseLimits.MaxDocumentBytes / 1024 / 1024} MB.", statusCode: StatusCodes.Status400BadRequest),
        CourseSlidesResult.TooManyFiles => Problem("Kurset har for mange filer.", statusCode: StatusCodes.Status400BadRequest),
        _ => throw new ArgumentOutOfRangeException(nameof(result), result, null)
    };

    // Beskederne fra modellerne er på dansk. Kunne JSON ikke læses, er der ingen besked til brugeren.
    private ObjectResult Invalid() => Problem(
        ModelState.Keys.Any(x => x.StartsWith('$')) ? "Serveren kunne ikke læse det, der blev sendt. Genindlæs siden, og prøv igen."
            : ModelState.Values.SelectMany(x => x.Errors).First().ErrorMessage,
        statusCode: StatusCodes.Status400BadRequest);
}
