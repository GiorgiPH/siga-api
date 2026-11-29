namespace Siga.Application.Features.Auth;

public sealed record UserProfileResponse(string UserName, string? Name, string? UserType)
{
    /// <summary>Permisos de la app móvil del usuario. Provisional: todos para usuarios activos (ADR-006).</summary>
#pragma warning disable CA1822 // AJUSTE: propiedad de instancia para que se serialice en el JSON
    public IReadOnlyList<string> Permissions => MobilePermissions.All;
#pragma warning restore CA1822
}

public sealed record AuthTokensResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    UserProfileResponse User)
{
#pragma warning disable CA1822 // AJUSTE: propiedad de instancia para que se serialice en el JSON
    public string TokenType => "Bearer";
#pragma warning restore CA1822
}
