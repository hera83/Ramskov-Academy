namespace web.Infrastructure.Authentication;

public static class AuthorizationPolicies
{
    /// <summary>Administratorer og root: administration af kurser.</summary>
    public const string AdminOnly = "AdminOnly";

    /// <summary>Kun root: administration af brugere.</summary>
    public const string RootOnly = "RootOnly";
}
