using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Siga.Application.Abstractions.Data;
using Siga.Application.Abstractions.Messaging;
using Siga.Application.Features.Sales;
using Siga.Application.Features.Sales.GetSalesDashboard;
using Siga.Domain.Common;
using Siga.Domain.Income;

namespace Siga.Application.Features.Income.GetIncomeDashboard;

/// <summary>
/// Ingresos = lo cobrado a clientes (dbo.Cobros.Pago &gt; 0). El centro de costos es el de la Factura/Remisión
/// pagada (TipoConcepto + ConceptoId = Folio); la cartera es el Saldo de los documentos no cancelados (ADR-008).
/// </summary>
internal sealed class GetIncomeDashboardQueryHandler(
    IApplicationDbContext db,
    IOptions<IncomeDashboardOptions> options,
    IOptions<SalesDashboardOptions> salesOptions,
    TimeProvider clock) : IQueryHandler<GetIncomeDashboardQuery, IncomeDashboardResponse>
{
    private const int MonthsPerYear = 12;
    private const int VisibleAccountDigits = 4;
    private const string AccountMask = "****";
    private const string UnknownCostCenterName = "Centro sin catálogo";
    private const string WithoutBankAccountName = "Sin cuenta bancaria";
    private const string UnnamedBankAccountName = "Cuenta sin nombre";
    private const string WithoutPaymentMethodName = "Sin forma de pago";

    public async Task<Result<IncomeDashboardResponse>> Handle(GetIncomeDashboardQuery query, CancellationToken ct)
    {
        var excluded = salesOptions.Value.ExcludedStatuses;
        var year = query.Year;
        var yearStart = new DateOnly(year, 1, 1);
        var start = new DateOnly(year - 1, 1, 1);
        var end = new DateOnly(year + 1, 1, 1);

        // Cobro cancelado = Pago en cero: solo cuentan los pagos positivos.
        var collections = db.CustomerPayments.AsNoTracking()
            .Where(c => c.Amount > 0 && c.Date >= start && c.Date < end);

        var byCostCenter = await (
                from c in collections
                from f in db.SalesInvoices.AsNoTracking()
                    .Where(f => c.ConceptType == CustomerPayment.InvoiceConcept && f.Folio == c.ConceptId).DefaultIfEmpty()
                from r in db.DeliveryNotes.AsNoTracking()
                    .Where(r => c.ConceptType == CustomerPayment.DeliveryNoteConcept && r.Folio == c.ConceptId).DefaultIfEmpty()
                select new
                {
                    CostCenterId = f != null ? f.CostCenterId : r != null ? r.CostCenterId : null,
                    c.Date,
                    c.Amount,
                })
            .GroupBy(x => new { x.CostCenterId, x.Date!.Value.Year, x.Date.Value.Month })
            .Select(g => new AmountRow(g.Key.CostCenterId, g.Key.Year, g.Key.Month, g.Sum(x => x.Amount ?? 0m)))
            .ToListAsync(ct);

        var byAccount = await collections
            .GroupBy(c => new { c.BankAccountId, c.Date!.Value.Year })
            .Select(g => new AccountRow(g.Key.BankAccountId, g.Key.Year, g.Sum(c => c.Amount ?? 0m)))
            .ToListAsync(ct);

        var byMethod = await collections
            .GroupBy(c => new { c.PaymentMethod, c.Date!.Value.Year })
            .Select(g => new MethodRow(g.Key.PaymentMethod, g.Key.Year, g.Sum(c => c.Amount ?? 0m)))
            .ToListAsync(ct);

        var costCenters = await ToCostCentersAsync(byCostCenter, year, ct);
        var unassignedRows = byCostCenter.Where(r => !r.CostCenterId.HasValue).ToList();
        var unassigned = unassignedRows.Count == 0
            ? null
            : new MonthlyAmountsResponse(ToMonths(unassignedRows, year), ToMonths(unassignedRows, year - 1));

        var summary = await GetSummaryAsync(collections.Where(c => c.Date >= yearStart), yearStart, end, excluded, ct);

        return new IncomeDashboardResponse(
            year,
            options.Value.Currency,
            clock.GetUtcNow(),
            await GetAvailableYearsAsync(ct),
            costCenters,
            unassigned,
            await ToBankAccountsAsync(byAccount, year, ct),
            ToPaymentMethods(byMethod, year),
            summary);
    }

    private async Task<List<CostCenterIncomeResponse>> ToCostCentersAsync(
        List<AmountRow> rows, int year, CancellationToken ct)
    {
        var ids = rows.Where(r => r.CostCenterId.HasValue).Select(r => r.CostCenterId!.Value).Distinct().ToList();
        var names = await db.CostCenters.AsNoTracking()
            .Where(c => ids.Contains(c.Id))
            .Select(c => new { c.Id, c.Name })
            .ToDictionaryAsync(c => c.Id, c => c.Name, ct);

        return rows
            .Where(r => r.CostCenterId.HasValue)
            .GroupBy(r => r.CostCenterId!.Value)
            .Select(g =>
            {
                var name = names.GetValueOrDefault(g.Key);
                return new CostCenterIncomeResponse(
                    g.Key.ToString(CultureInfo.InvariantCulture),
                    string.IsNullOrWhiteSpace(name) ? UnknownCostCenterName : name.Trim(),
                    ToMonths(g, year),
                    ToMonths(g, year - 1));
            })
            .OrderByDescending(c => c.Months.Sum())
            .ThenBy(c => c.Name, StringComparer.Ordinal)
            .ToList();
    }

    private async Task<List<IncomeBreakdownResponse>> ToBankAccountsAsync(
        List<AccountRow> rows, int year, CancellationToken ct)
    {
        var ids = rows.Where(r => r.BankAccountId.HasValue).Select(r => r.BankAccountId!.Value).Distinct().ToList();
        var accounts = await db.BankAccounts.AsNoTracking()
            .Where(a => ids.Contains(a.Id))
            .Select(a => new { a.Id, a.Name, a.AccountNumber })
            .ToDictionaryAsync(a => a.Id, ct);

        return Rank(rows
            .GroupBy(r => r.BankAccountId)
            .Select(g =>
            {
                if (g.Key is not { } id)
                    return Breakdown(null, WithoutBankAccountName, null, g, year);

                var account = accounts.GetValueOrDefault(id);
                var name = string.IsNullOrWhiteSpace(account?.Name) ? UnnamedBankAccountName : account.Name.Trim();
                return Breakdown(id.ToString(CultureInfo.InvariantCulture), name, Mask(account?.AccountNumber), g, year);
            }));
    }

    private static List<IncomeBreakdownResponse> ToPaymentMethods(List<MethodRow> rows, int year) =>
        Rank(rows
            .GroupBy(r => string.IsNullOrWhiteSpace(r.PaymentMethod) ? null : r.PaymentMethod.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => Breakdown(g.Key, g.Key ?? WithoutPaymentMethodName, null, g, year)));

    private async Task<IncomeSummaryResponse> GetSummaryAsync(
        IQueryable<CustomerPayment> yearCollections, DateOnly yearStart, DateOnly end, string[] excluded, CancellationToken ct)
    {
        var collected = await yearCollections
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Count = g.Count(),
                Surcharges = g.Sum(c => c.Surcharge ?? 0m),
                Discounts = g.Sum(c => c.Discount ?? 0m),
            })
            .FirstOrDefaultAsync(ct);

        var invoices = db.SalesInvoices.AsNoTracking().Where(f => f.Status == null || !excluded.Contains(f.Status));
        var deliveryNotes = db.DeliveryNotes.AsNoTracking().Where(r => r.Status == null || !excluded.Contains(r.Status));

        var billed =
            await invoices.Where(f => f.Date >= yearStart && f.Date < end).SumAsync(f => f.Total, ct) +
            await deliveryNotes.Where(r => r.Date >= yearStart && r.Date < end).SumAsync(r => r.Total ?? 0m, ct);

        var pendingInvoices = invoices.Where(f => f.Balance > 0);
        var pendingDeliveryNotes = deliveryNotes.Where(r => r.Balance > 0);
        var receivable =
            await pendingInvoices.SumAsync(f => f.Balance, ct) +
            await pendingDeliveryNotes.SumAsync(r => r.Balance ?? 0m, ct);
        var receivableDocuments =
            await pendingInvoices.CountAsync(ct) + await pendingDeliveryNotes.CountAsync(ct);

        return new IncomeSummaryResponse(
            collected?.Count ?? 0,
            collected?.Surcharges ?? 0m,
            collected?.Discounts ?? 0m,
            billed,
            receivable,
            receivableDocuments);
    }

    /// <summary>Rango continuo de años con cobros (incluye siempre el actual), como el tablero de ventas.</summary>
    private async Task<IReadOnlyList<int>> GetAvailableYearsAsync(CancellationToken ct)
    {
        var years = db.CustomerPayments.Where(c => c.Amount > 0 && c.Date != null).Select(c => (int?)c.Date!.Value.Year);

        var currentYear = clock.GetUtcNow().Year;
        var first = await years.MinAsync(ct) ?? currentYear;
        var last = await years.MaxAsync(ct) ?? currentYear;

        first = Math.Max(GetIncomeDashboardQuery.MinYear, Math.Min(first, currentYear));
        last = Math.Min(currentYear + 1, Math.Max(last, currentYear));

        return Enumerable.Range(first, last - first + 1).ToList();
    }

    /// <summary>Solo los últimos dígitos de la cuenta (AGENTS §7.1): nunca el número completo.</summary>
    private static string? Mask(string? accountNumber)
    {
        if (string.IsNullOrWhiteSpace(accountNumber))
            return null;
        var compact = accountNumber.Replace(" ", string.Empty, StringComparison.Ordinal).Trim();
        return AccountMask + compact[Math.Max(0, compact.Length - VisibleAccountDigits)..];
    }

    private static IncomeBreakdownResponse Breakdown(
        string? code, string name, string? detail, IEnumerable<YearAmount> rows, int year)
    {
        var list = rows.ToList();
        return new IncomeBreakdownResponse(
            code,
            name,
            detail,
            list.Where(r => r.Year == year).Sum(r => r.Amount),
            list.Where(r => r.Year == year - 1).Sum(r => r.Amount));
    }

    private static List<IncomeBreakdownResponse> Rank(IEnumerable<IncomeBreakdownResponse> items) =>
        items
            .Where(i => i.Amount > 0 || i.PreviousAmount > 0)
            .OrderByDescending(i => i.Amount)
            .ThenByDescending(i => i.PreviousAmount)
            .ThenBy(i => i.Name, StringComparer.Ordinal)
            .ToList();

    private static decimal[] ToMonths(IEnumerable<AmountRow> rows, int year)
    {
        var months = new decimal[MonthsPerYear];
        foreach (var row in rows.Where(r => r.Year == year))
            months[row.Month - 1] += row.Amount;
        return months;
    }

    private abstract record YearAmount(int Year, decimal Amount);

    private sealed record AmountRow(int? CostCenterId, int Year, int Month, decimal Amount);

    private sealed record AccountRow(int? BankAccountId, int Year, decimal Amount) : YearAmount(Year, Amount);

    private sealed record MethodRow(string? PaymentMethod, int Year, decimal Amount) : YearAmount(Year, Amount);
}
