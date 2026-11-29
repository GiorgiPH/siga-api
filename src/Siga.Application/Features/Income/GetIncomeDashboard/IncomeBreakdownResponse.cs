namespace Siga.Application.Features.Income.GetIncomeDashboard;

/// <summary>Cobrado de un grupo (cuenta bancaria o forma de pago) en el año y el anterior.</summary>
/// <param name="Code">Clave del grupo; <c>null</c> cuando el cobro no tiene el dato (p. ej. sin cuenta).</param>
/// <param name="Name">Nombre a mostrar.</param>
/// <param name="Detail">Dato complementario opcional (cuenta enmascarada, p. ej. <c>****1234</c>).</param>
/// <param name="Amount">Cobrado en el año consultado.</param>
/// <param name="PreviousAmount">Cobrado en el año anterior.</param>
public sealed record IncomeBreakdownResponse(
    string? Code,
    string Name,
    string? Detail,
    decimal Amount,
    decimal PreviousAmount);
