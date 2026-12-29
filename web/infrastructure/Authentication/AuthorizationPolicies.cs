namespace web.Infrastructure.Authentication;

public static class AuthorizationPolicies
{
    /// <summary>Administratorer og root: administration af kurser og brugere.</summary>
    public const string AdminOnly = "AdminOnly";
}
