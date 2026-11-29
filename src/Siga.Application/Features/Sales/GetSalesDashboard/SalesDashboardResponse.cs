namespace Siga.Application.Features.Sales.GetSalesDashboard;

/// <summary>Tablero anual de ventas.</summary>
/// <param name="Year">Año consultado.</param>
/// <param name="Currency">Moneda de los importes (ISO 4217).</param>
/// <param name="GeneratedAt">Momento (UTC) en que se calculó el tablero.</param>
/// <param name="AvailableYears">Años con información, en orden ascendente.</param>
/// <param name="CostCenters">Ventas por centro de costos, ordenadas de mayor a menor en el año.</param>
/// <param name="Unassigned">Ventas y otros ingresos sin centro de costos; <c>null</c> si no hay.</param>
public sealed record SalesDashboardResponse(
    int Year,
    string Currency,
    DateTimeOffset GeneratedAt,
    IReadOnlyList<int> AvailableYears,
    IReadOnlyList<CostCenterSalesResponse> CostCenters,
    MonthlyAmountsResponse? Unassigned);
