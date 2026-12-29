using web.Repositories.Users.Dtos;

namespace web.ViewModels.Users;

public static class UsersViewModelMapper
{
    public static IndexUsersViewModel ToIndexUsersViewModel(this List<UserDto> users, Guid? ownUserId) => new()
    {
        Users = users.Select(x => new UserListItemViewModel
        {
            Id = x.Id,
            UserName = x.UserName,
            DisplayName = x.DisplayName,
            Role = x.IsRoot ? "Root" : x.IsAdmin ? "Administrator" : "Underviser",
            IsRoot = x.IsRoot,
            IsOwnUser = x.Id == ownUserId,
            IsActive = x.IsActive,
            LastLoginAt = x.LastLoginAt
        }).ToList()
    };

    public static EditUsersViewModel ToEditUsersViewModel(this UserDto user) => new()
    {
        UserName = user.UserName,
        DisplayName = user.DisplayName,
        IsAdmin = user.IsAdmin,
        IsActive = user.IsActive
    };

    public static ResetPasswordUsersViewModel ToResetPasswordUsersViewModel(this UserDto user) => new() { UserName = user.UserName };

    public static CreateUserDto ToCreateUserDto(this CreateUsersViewModel model) => new()
    {
        UserName = model.UserName,
        DisplayName = model.DisplayName,
        Password = model.Password,
        IsAdmin = model.IsAdmin
    };

    public static UpdateUserDto ToUpdateUserDto(this EditUsersViewModel model) => new()
    {
        DisplayName = model.DisplayName,
        IsAdmin = model.IsAdmin,
        IsActive = model.IsActive
    };
}
