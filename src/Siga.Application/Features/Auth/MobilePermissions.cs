namespace Siga.Application.Features.Auth;

/// <summary>
/// Permisos de la app móvil (claim <c>permissions</c> y políticas de autorización).
/// Provisional: hoy todo usuario activo recibe todos (ver ADR-006).
/// </summary>
public static class MobilePermissions
{
    public const string ClaimType = "permissions";

    public const string DashboardRead = "mobile.dashboard.read";
    public const string FinanceRead = "mobile.finance.read";
    public const string ApprovalsRead = "mobile.approvals.read";
    public const string ActivityLogRead = "mobile.activitylog.read";

    public static IReadOnlyList<string> All { get; } = [DashboardRead, FinanceRead, ApprovalsRead, ActivityLogRead];
}
