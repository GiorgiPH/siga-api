using Siga.Application.Abstractions.Messaging;

namespace Siga.Application.Features.Income.GetIncomeDashboard;

/// <summary>Resumen anual de lo cobrado a clientes por mes, centro de costos, cuenta y forma de pago.</summary>
public sealed record GetIncomeDashboardQuery(int Year) : IQuery<IncomeDashboardResponse>
{
    /// <summary>Primer año que se puede consultar.</summary>
    public const int MinYear = 2000;
}
