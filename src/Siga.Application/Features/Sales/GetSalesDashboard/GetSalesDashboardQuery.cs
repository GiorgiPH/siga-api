using Siga.Application.Abstractions.Messaging;

namespace Siga.Application.Features.Sales.GetSalesDashboard;

/// <summary>Resumen anual de ventas por mes y centro de costos, comparado contra el año anterior.</summary>
public sealed record GetSalesDashboardQuery(int Year) : IQuery<SalesDashboardResponse>
{
    /// <summary>Primer año que se puede consultar.</summary>
    public const int MinYear = 2000;
}
