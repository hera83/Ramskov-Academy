using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using web.Infrastructure.Authentication;
using web.Repositories.Users.Dtos;
using web.Repositories.Users.Interfaces;
using web.ViewModels.Users;

namespace web.Controllers;

// Root er den eneste, der styrer brugere, og root kan ikke rettes her. Derfor kan ingen låse sig selv eller andre ude af systemet.
[Authorize(Policy = AuthorizationPolicies.RootOnly)]
public class UsersController(IUserRepository userRepository) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var users = await userRepository.GetAllAsync(cancellationToken);
        return View(users.ToIndexUsersViewModel());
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
        return updated is null ? NotFound() : RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ResetPassword(Guid id, CancellationToken cancellationToken)
    {
        var user = await GetEditableAsync(id, cancellationToken);
        return user is null ? NotFound() : View(user.ToResetPasswordUsersViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> ResetPassword(Guid id, ResetPasswordUsersViewModel model, CancellationToken cancellationToken)
    {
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
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await userRepository.DeleteAsync(id, cancellationToken) ? RedirectToAction(nameof(Index)) : NotFound();

    private async Task<UserDto?> GetEditableAsync(Guid id, CancellationToken cancellationToken) =>
        await userRepository.GetByIdAsync(id, cancellationToken) is { IsRoot: false } user ? user : null;
}
