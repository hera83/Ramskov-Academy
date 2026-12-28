using web.Extensions;
using web.Managers.Courses;
using web.Managers.Courses.Dtos;
using web.Repositories.Courses.Dtos;

namespace web.ViewModels.CourseDocuments;

public static class CourseDocumentsViewModelMapper
{
    public static CourseDocumentViewModel ToCourseDocumentViewModel(this CourseDocumentDto document) => new()
    {
        Id = document.File.Id,
        CourseSlug = document.CourseSlug,
        CourseTitle = document.CourseTitle,
        FileName = document.File.OriginalFileName,
        Extension = Path.GetExtension(document.File.OriginalFileName),
        Size = document.File.SizeBytes.ToFileSize(),
        ChangedAt = document.File.CorrectedAt ?? document.File.CreatedAt,
        MentionedOn = document.MentionedOnSlides switch
        {
            [] => string.Empty,
            [var only] => $"slide {only}",
            [.. var first, var last] => $"slide {string.Join(", ", first)} og {last}"
        }
    };

    public static ReplaceCourseDocumentsViewModel ToReplaceCourseDocumentsViewModel(this CourseDocumentDto document) =>
        new() { Document = document.ToCourseDocumentViewModel() };

    /// <summary>Fylder det, der vises om kurset. Brugerens valg i formularen bliver stående.</summary>
    public static CreateCourseDocumentsViewModel WithCourse(this CreateCourseDocumentsViewModel model, CourseDto course)
    {
        model.CourseSlug = course.Slug;
        model.CourseTitle = course.Title;
        model.Accept = string.Join(",", CourseDocumentChecker.AllowedExtensions);
        return model;
    }

    public static CourseUploadDto ToCourseUploadDto(this IFormFile file) => new() { FileName = Path.GetFileName(file.FileName), OpenRead = file.OpenReadStream };

    /// <summary>Hvorfor filen blev afvist.</summary>
    /// <param name="result">Udfaldet.</param>
    /// <param name="fileName">Navnet på dokumentet i kurset.</param>
    public static string ToErrorText(this SaveCourseDocumentResult result, string fileName) => result switch
    {
        SaveCourseDocumentResult.Empty => "Filen er tom.",
        SaveCourseDocumentResult.TooLarge => $"Filen er for stor. Et dokument må højst fylde {CourseLimits.MaxDocumentBytes.ToFileSize()}.",
        SaveCourseDocumentResult.TypeNotAllowed => $"Filtypen kan ikke bruges. Vælg en af disse: {string.Join(", ", CourseDocumentChecker.AllowedExtensions)}.",
        SaveCourseDocumentResult.DifferentType => $"Filen skal være af samme type som {fileName}.",
        SaveCourseDocumentResult.Invalid => "Filen er ødelagt, beskyttet med adgangskode eller en anden type, end navnet siger. Åbn den, og gem den igen.",
        SaveCourseDocumentResult.InvalidName => "Filens navn har ingen bogstaver eller tal, der kan bruges. Omdøb den, og prøv igen.",
        SaveCourseDocumentResult.AlreadyExists => $"Kurset har allerede et dokument med navnet {fileName}. Erstat det, eller omdøb filen.",
        SaveCourseDocumentResult.TooManyFiles => $"Kurset har for mange filer. Et kursus må højst have {CourseLimits.MaxFilesPerCourse}.",
        _ => throw new ArgumentOutOfRangeException(nameof(result), result, null)
    };
}
