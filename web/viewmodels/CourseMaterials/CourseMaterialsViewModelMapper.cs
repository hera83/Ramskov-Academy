using web.Extensions;
using web.Infrastructure.Slides;
using web.Managers.CourseMaterials.Dtos;
using web.Managers.Courses;
using web.Managers.Courses.Dtos;
using web.Repositories.Courses.Dtos;
using web.ViewModels.Courses;

namespace web.ViewModels.CourseMaterials;

public static class CourseMaterialsViewModelMapper
{
    public static CourseUploadDto ToCourseUploadDto(this IFormFile file) => new() { FileName = Path.GetFileName(file.FileName), OpenRead = file.OpenReadStream };

    public static ChangeCourseMaterialsViewModel ToChangeCourseMaterialsViewModel(this ChangedMaterialDto change, CourseDto course, string message) => new()
    {
        Message = message,
        Path = change.Path,
        Materials = course.ToMaterialsCoursesViewModel()
    };

    /// <summary>Hvorfor ændringen blev afvist.</summary>
    public static string ToErrorText(this ChangedMaterialDto change)
    {
        var name = CourseFormat.NameOf(change.Path);
        return change.Result switch
        {
            CourseMaterialResult.NotFound => "Filen eller mappen findes ikke længere.",
            CourseMaterialResult.Changed => "En anden har ændret materialerne i mellemtiden. Åbn dem igen, og prøv en gang til.",
            CourseMaterialResult.Empty => "Filen er tom.",
            CourseMaterialResult.TooLarge => $"Filen er for stor. Et dokument må højst fylde {CourseLimits.MaxDocumentBytes.ToFileSize()}, og Markdown højst {((long)CourseLimits.MaxMarkdownBytes).ToFileSize()}.",
            CourseMaterialResult.DifferentType => $"Filen skal være af samme type som {name}.",
            CourseMaterialResult.Invalid => "Filen er ødelagt, beskyttet med adgangskode eller en anden type, end navnet siger. Åbn den, og gem den igen.",
            CourseMaterialResult.InvalidName => "Navnet kan ikke bruges dér. Det skal have mindst ét bogstav eller tal, og stien må ikke blive for lang.",
            CourseMaterialResult.AlreadyExists => $"Der findes allerede noget med navnet {name}.",
            CourseMaterialResult.TooManyFiles => $"Kurset har for mange filer. Et kursus må højst have {CourseLimits.MaxFilesPerCourse}.",
            CourseMaterialResult.IntoItself => "En mappe kan ikke flyttes ind i sig selv.",
            _ => throw new ArgumentOutOfRangeException(nameof(change), change.Result, null)
        };
    }
}
