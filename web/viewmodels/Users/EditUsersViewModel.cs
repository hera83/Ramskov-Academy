using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace web.ViewModels.Users;

public class EditUsersViewModel
{
    /// <summary>Kun til visning. Brugernavnet kan ikke ændres.</summary>
    [BindNever]
    [Display(Name = "Brugernavn")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv et navn.")]
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "Navn")]
    public string DisplayName { get; set; } = string.Empty;

    [Display(Name = "Rolle")]
    public bool IsAdmin { get; set; }

    [Display(Name = "Aktiv")]
    public bool IsActive { get; set; }
}
