# Users (repository)

**Formål:** Brugere, adgangskoder og root-brugeren.
**Brug det når:** opgaven handler om login, brugere eller roller.
**Brug det ikke til:** at læse, hvem der er logget ind. Det står i `User` (`UserPrincipalFactory.GetUserId(User)`).
**Tabeller/filer:** `Users`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `EnsureRootAsync(string? userName, string? password)` | Gør root-brugeren lig konfigurationen. Kaldes kun ved opstart i `Program.cs`. |
| `GetAllAsync()` | Alle brugere sorteret efter brugernavn, også root. |
| `GetByIdAsync(Guid id)` | Én bruger, eller `null`. Bruges også af `UserCookieEvents` ved hvert request. |
| `ValidateCredentialsAsync(string userName, string password)` | Aktiv bruger med korrekt adgangskode, ellers `null`. Sætter `LastLoginAt`. |
| `CreateAsync(CreateUserDto dto)` | Opretter en bruger, eller `null`, hvis brugernavnet findes. |
| `UpdateAsync(Guid id, UpdateUserDto dto)` | Retter en bruger, eller `null`. Ny rolle eller status logger brugeren ud. |
| `SetPasswordAsync(Guid id, string newPassword)` | Sætter en ny adgangskode og logger brugeren ud. |
| `ChangePasswordAsync(Guid id, string currentPassword, string newPassword)` | Brugerens egen ændring. `null`, hvis den nuværende adgangskode er forkert. |
| `DeleteAsync(Guid id)` | `true`, hvis rækken fandtes. |

## Faldgruber
- `UpdateAsync`, `SetPasswordAsync`, `ChangePasswordAsync` og `DeleteAsync` finder aldrig root. Root ændres kun via konfigurationen.
- Efter `ChangePasswordAsync` skal brugeren logges ind igen, ellers afvises cookien.
