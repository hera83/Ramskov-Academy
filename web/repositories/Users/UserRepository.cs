using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Data.Models;
using web.Repositories.Users.Dtos;
using web.Repositories.Users.Interfaces;
using web.Repositories.Users.Mappers;

namespace web.Repositories.Users;

public class UserRepository(WebDbContext dbContext) : IUserRepository
{
    public const int MinPasswordLength = 6;

    /// <summary>Root har adgang til alt og har derfor et strengere krav.</summary>
    public const int MinRootPasswordLength = 12;

    private static readonly PasswordHasher<User> Hasher = new();

    // Bruges, når brugernavnet ikke findes, så svartiden ikke afslører, om brugeren findes.
    private static readonly string DummyHash = Hasher.HashPassword(new User(), Guid.NewGuid().ToString());

    // Root følger konfigurationen og kan kun ændres af EnsureRootAsync.
    private IQueryable<User> EditableUsers => dbContext.Users.Where(x => !x.IsRoot);

    public async Task<EnsureRootResult> EnsureRootAsync(string? userName, string? password, CancellationToken cancellationToken = default)
    {
        var root = await dbContext.Users.FirstOrDefaultAsync(x => x.IsRoot, cancellationToken);

        if (string.IsNullOrEmpty(password))
        {
            if (root is { IsActive: true })
            {
                root.IsActive = false;
                root.SecurityStamp = Guid.NewGuid();
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            return EnsureRootResult.Disabled;
        }

        userName = userName?.Trim();
        if (string.IsNullOrEmpty(userName))
        {
            return EnsureRootResult.UserNameMissing;
        }

        if (password.Length < MinRootPasswordLength)
        {
            return EnsureRootResult.PasswordTooShort;
        }

        if (await EditableUsers.AnyAsync(x => x.UserName == userName, cancellationToken))
        {
            return EnsureRootResult.UserNameTaken;
        }

        if (root is null)
        {
            root = new User { IsRoot = true, IsAdmin = true, IsActive = false };
            dbContext.Users.Add(root);
        }

        var samePassword = root.PasswordHash.Length > 0 &&
            Hasher.VerifyHashedPassword(root, root.PasswordHash, password) != PasswordVerificationResult.Failed;
        if (root.UserName != userName || !root.IsActive || !samePassword)
        {
            root.UserName = userName;
            root.DisplayName = userName;
            root.IsActive = true;
            root.SecurityStamp = Guid.NewGuid();
            if (!samePassword)
            {
                root.PasswordHash = Hasher.HashPassword(root, password);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return EnsureRootResult.Ready;
    }

    public Task<List<UserDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        dbContext.Users.AsNoTracking()
            .OrderBy(x => x.UserName)
            .Select(UserMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<UserDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Users.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(UserMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<UserDto?> ValidateCredentialsAsync(string userName, string password, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Users.FirstOrDefaultAsync(x => x.UserName == userName.Trim(), cancellationToken);
        if (entity is null || !entity.IsActive)
        {
            Hasher.VerifyHashedPassword(new User(), DummyHash, password);
            return null;
        }

        var result = Hasher.VerifyHashedPassword(entity, entity.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed)
        {
            return null;
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            entity.PasswordHash = Hasher.HashPassword(entity, password);
        }

        entity.LastLoginAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<UserDto?> CreateAsync(CreateUserDto dto, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Users.AnyAsync(x => x.UserName == dto.UserName.Trim(), cancellationToken))
        {
            return null;
        }

        var entity = dto.ToEntity();
        entity.PasswordHash = Hasher.HashPassword(entity, dto.Password);
        dbContext.Users.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<UserDto?> UpdateAsync(Guid id, UpdateUserDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await EditableUsers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> SetPasswordAsync(Guid id, string newPassword, CancellationToken cancellationToken = default)
    {
        var entity = await EditableUsers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        entity.PasswordHash = Hasher.HashPassword(entity, newPassword);
        entity.SecurityStamp = Guid.NewGuid();
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<UserDto?> ChangePasswordAsync(Guid id, string currentPassword, string newPassword, CancellationToken cancellationToken = default)
    {
        var entity = await EditableUsers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null || Hasher.VerifyHashedPassword(entity, entity.PasswordHash, currentPassword) == PasswordVerificationResult.Failed)
        {
            return null;
        }

        entity.PasswordHash = Hasher.HashPassword(entity, newPassword);
        entity.SecurityStamp = Guid.NewGuid();
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await EditableUsers.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
}
