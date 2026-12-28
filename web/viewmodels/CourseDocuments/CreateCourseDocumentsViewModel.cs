using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace web.ViewModels.CourseDocuments;

public class CreateCourseDocumentsViewModel
{
    [ValidateNever]
    public string CourseSlug { get; set; } = string.Empty;

    [ValidateNever]
    public string CourseTitle { get; set; } = string.Empty;

    /// <summary>Filtyperne til filvælgeren, fx .docx,.pdf.</summary>
    [ValidateNever]
    public string Accept { get; set; } = string.Empty;

    [Display(Name = "Hvor skal dokumentet stå?")]
    public bool IsExercise { get; set; }

    [Required(ErrorMessage = "Vælg en fil.")]
    [Display(Name = "Dokument")]
    public IFormFile? File { get; set; }

    /// <summary>Det dokument, der har navnet i forvejen.</summary>
    [ValidateNever]
    public Guid? ExistingId { get; set; }
}
