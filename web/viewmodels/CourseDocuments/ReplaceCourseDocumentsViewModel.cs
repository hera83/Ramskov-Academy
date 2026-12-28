using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace web.ViewModels.CourseDocuments;

public class ReplaceCourseDocumentsViewModel
{
    [ValidateNever]
    public CourseDocumentViewModel Document { get; set; } = new();

    [Required(ErrorMessage = "Vælg en fil.")]
    [Display(Name = "Det rettede dokument")]
    public IFormFile? File { get; set; }
}
