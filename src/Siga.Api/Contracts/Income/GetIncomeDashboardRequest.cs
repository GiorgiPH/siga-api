using Siga.Application.Features.Income.GetIncomeDashboard;

namespace Siga.Api.Contracts.Income;

/// <summary>Parámetros del tablero de ingresos.</summary>
public sealed record GetIncomeDashboardRequest
{
    /// <summary>Año a consultar (2000 al año siguiente al actual). Obligatorio.</summary>
    public int? Year { get; init; }

    // Un año ausente se normaliza a 0 para que el validador responda 422 OUT_OF_RANGE.
    public GetIncomeDashboardQuery ToQuery() => new(Year ?? 0);
}
