using Siga.Application.Features.Sales.GetSalesDashboard;

namespace Siga.Application.Features.Income.GetIncomeDashboard;

/// <summary>Tablero anual de ingresos (cobros a clientes).</summary>
/// <param name="Year">Año consultado.</param>
/// <param name="Currency">Moneda de los importes (ISO 4217).</param>
/// <param name="GeneratedAt">Momento (UTC) en que se calculó el tablero.</param>
/// <param name="AvailableYears">Años con cobros, en orden ascendente.</param>
/// <param name="CostCenters">Cobrado por centro de costos del documento pagado, de mayor a menor en el año.</param>
/// <param name="Unassigned">Cobrado sin documento o sin centro de costos; <c>null</c> si no hay.</param>
/// <param name="BankAccounts">Cobrado por cuenta bancaria de depósito, de mayor a menor en el año.</param>
/// <param name="PaymentMethods">Cobrado por forma de pago, de mayor a menor en el año.</param>
/// <param name="Summary">Indicadores de cobranza del año y cartera actual.</param>
public sealed record IncomeDashboardResponse(
    int Year,
    string Currency,
    DateTimeOffset GeneratedAt,
    IReadOnlyList<int> AvailableYears,
    IReadOnlyList<CostCenterIncomeResponse> CostCenters,
    MonthlyAmountsResponse? Unassigned,
    IReadOnlyList<IncomeBreakdownResponse> BankAccounts,
    IReadOnlyList<IncomeBreakdownResponse> PaymentMethods,
    IncomeSummaryResponse Summary);
