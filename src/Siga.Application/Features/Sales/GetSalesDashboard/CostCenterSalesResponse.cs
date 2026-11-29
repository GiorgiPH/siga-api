namespace Siga.Application.Features.Sales.GetSalesDashboard;

/// <summary>Ventas mensuales de un centro de costos.</summary>
/// <param name="Code">Clave del centro de costos.</param>
/// <param name="Name">Nombre del centro de costos.</param>
/// <param name="Months">12 importes (enero a diciembre) del año consultado.</param>
/// <param name="PreviousMonths">12 importes (enero a diciembre) del año anterior.</param>
public sealed record CostCenterSalesResponse(
    string Code,
    string Name,
    IReadOnlyList<decimal> Months,
    IReadOnlyList<decimal> PreviousMonths);
