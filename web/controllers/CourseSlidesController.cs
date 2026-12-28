using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using web.Infrastructure.Authentication;
using web.Managers.CourseSlides.Dtos;
using web.Managers.CourseSlides.Interfaces;
using web.ViewModels.CourseSlides;

namespace web.Controllers;

/// <summary>Rettelser af noter og tider på kursussiden. Tager og svarer med JSON. Fejl er ProblemDetails.</summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class CourseSlidesController(ICourseSlideManager slideManager) : Controller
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

    private Guid? UserId => UserPrincipalFactory.GetUserId(User);

    private IActionResult Answer(ChangedSlidesDto change) => change.Result switch
    {
        CourseSlidesResult.Success => Json(change.ToChangeCourseSlidesViewModel()),
        CourseSlidesResult.NotFound => Problem("Kurset eller slidet findes ikke længere.", statusCode: StatusCodes.Status404NotFound),
        CourseSlidesResult.Changed => Problem("En anden har ændret kurset i mellemtiden.", statusCode: StatusCodes.Status409Conflict),
        _ => throw new ArgumentOutOfRangeException(nameof(change), change.Result, null)
    };

    // Beskederne fra modellerne er på dansk. Kunne JSON ikke læses, er der ingen besked til brugeren.
    private ObjectResult Invalid() => Problem(
        ModelState.Keys.Any(x => x.StartsWith('$')) ? "Serveren kunne ikke læse det, der blev sendt. Genindlæs siden, og prøv igen."
            : ModelState.Values.SelectMany(x => x.Errors).First().ErrorMessage,
        statusCode: StatusCodes.Status400BadRequest);
}
