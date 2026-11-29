namespace Siga.Application.Features.Sales.GetSalesDashboard;

/// <summary>Importes mensuales del año consultado y del anterior.</summary>
/// <param name="Months">12 importes (enero a diciembre) del año consultado.</param>
/// <param name="PreviousMonths">12 importes (enero a diciembre) del año anterior.</param>
public sealed record MonthlyAmountsResponse(
    IReadOnlyList<decimal> Months,
    IReadOnlyList<decimal> PreviousMonths);
