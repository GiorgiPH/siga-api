namespace Siga.Application.Features.Income.GetIncomeDashboard;

/// <summary>Indicadores de cobranza.</summary>
/// <param name="CollectionCount">Número de cobros vigentes (pago mayor a cero) del año consultado.</param>
/// <param name="Surcharges">Recargos cobrados en el año consultado.</param>
/// <param name="Discounts">Descuentos otorgados al cobrar en el año consultado.</param>
/// <param name="BilledTotal">Facturas + remisiones del año consultado (sin canceladas), para el % cobrado.</param>
/// <param name="ReceivableBalance">Cartera: saldo pendiente actual de facturas y remisiones no canceladas (todos los años).</param>
/// <param name="ReceivableDocuments">Número de facturas y remisiones con saldo pendiente.</param>
public sealed record IncomeSummaryResponse(
    int CollectionCount,
    decimal Surcharges,
    decimal Discounts,
    decimal BilledTotal,
    decimal ReceivableBalance,
    int ReceivableDocuments);
