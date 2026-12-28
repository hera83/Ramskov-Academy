namespace web.Repositories.Users.Dtos;

public enum EnsureRootResult
{
    /// <summary>Root findes og svarer til konfigurationen.</summary>
    Ready,

    /// <summary>Koden er tom, så root er slået fra.</summary>
    Disabled,

    UserNameMissing,
    PasswordTooShort,

    /// <summary>Brugernavnet tilhører en almindelig bruger.</summary>
    UserNameTaken
}
