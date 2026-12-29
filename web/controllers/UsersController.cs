using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using web.Infrastructure.Authentication;
using web.Repositories.Users.Dtos;
using web.Repositories.Users.Interfaces;
using web.ViewModels.Users;

namespace web.Controllers;

// Root kan ikke rettes her, og en administrator kan ikke fjerne sin egen adgang. Derfor er der altid en, der kan styre brugerne.
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class UsersController(IUserRepository userRepository) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var users = await userRepository.GetAllAsync(cancellationToken);
        return View(users.ToIndexUsersViewModel(UserPrincipalFactory.GetUserId(User)));
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateUsersViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(CreateUsersViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (await userRepository.CreateAsync(model.ToCreateUserDto(), cancellationToken) is null)
        {
            ModelState.AddModelError(nameof(model.UserName), "Brugernavnet findes allerede.");
            return View(model);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var user = await GetEditableAsync(id, cancellationToken);
        return user is null ? NotFound() : View(user.ToEditUsersViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, EditUsersViewModel model, CancellationToken cancellationToken)
    {
        if (IsOwnUser(id) && !(model.IsAdmin && model.IsActive))
        {
            ModelState.AddModelError(string.Empty, "Du kan ikke deaktivere dig selv eller fjerne din egen administratorrolle.");
        }

        if (!ModelState.IsValid)
        {
            var user = await GetEditableAsync(id, cancellationToken);
            if (user is null)
            {
                return NotFound();
            }

            model.UserName = user.UserName;
            return View(model);
        }

        var updated = await userRepository.UpdateAsync(id, model.ToUpdateUserDto(), cancellationToken);
        if (updated is null)
        {
            return NotFound();
        }

        if (IsOwnUser(id))
        {
            // Navnet i topmenuen står i login-cookien.
            var login = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, UserPrincipalFactory.Create(updated), login.Properties);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ResetPassword(Guid id, CancellationToken cancellationToken)
    {
        if (IsOwnUser(id))
        {
            return RedirectToChangePassword();
        }

        var user = await GetEditableAsync(id, cancellationToken);
        return user is null ? NotFound() : View(user.ToResetPasswordUsersViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> ResetPassword(Guid id, ResetPasswordUsersViewModel model, CancellationToken cancellationToken)
    {
        if (IsOwnUser(id))
        {
            return RedirectToChangePassword();
        }

        if (!ModelState.IsValid)
        {
            var user = await GetEditableAsync(id, cancellationToken);
            if (user is null)
            {
                return NotFound();
            }

            model.UserName = user.UserName;
            return View(model);
        }

        return await userRepository.SetPasswordAsync(id, model.NewPassword, cancellationToken) ? RedirectToAction(nameof(Index)) : NotFound();
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (IsOwnUser(id))
        {
            return BadRequest();
        }

        return await userRepository.DeleteAsync(id, cancellationToken) ? RedirectToAction(nameof(Index)) : NotFound();
    }

    // Root er ikke med: den kan slet ikke rettes her (GetEditableAsync og repositoriet).
    private bool IsOwnUser(Guid id) =>
        !User.IsInRole(UserClaimTypes.RootRole) && UserPrincipalFactory.GetUserId(User) == id;

    // Ens egen adgangskode kræver altid den nuværende.
    private RedirectToActionResult RedirectToChangePassword() =>
        RedirectToAction(nameof(AccountController.ChangePassword), "Account");

    private async Task<UserDto?> GetEditableAsync(Guid id, CancellationToken cancellationToken) =>
        await userRepository.GetByIdAsync(id, cancellationToken) is { IsRoot: false } user ? user : null;
}
