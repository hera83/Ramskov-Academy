namespace web.ViewModels.Users;

public class UserListItemViewModel
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsRoot { get; set; }

    /// <summary>Den bruger, der er logget ind.</summary>
    public bool IsOwnUser { get; set; }

    public bool IsActive { get; set; }
    public DateTime? LastLoginAt { get; set; }
}
