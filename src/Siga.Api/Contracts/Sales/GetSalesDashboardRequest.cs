using Siga.Application.Features.Sales.GetSalesDashboard;

namespace Siga.Api.Contracts.Sales;

/// <summary>Parámetros del tablero de ventas.</summary>
public sealed record GetSalesDashboardRequest
{
    /// <summary>Año a consultar (2000 al año siguiente al actual). Obligatorio.</summary>
    public int? Year { get; init; }

    // Un año ausente se normaliza a 0 para que el validador responda 422 OUT_OF_RANGE.
    public GetSalesDashboardQuery ToQuery() => new(Year ?? 0);
}
