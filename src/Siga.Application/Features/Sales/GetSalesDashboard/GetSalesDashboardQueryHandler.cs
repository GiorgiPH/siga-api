using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Siga.Application.Abstractions.Data;
using Siga.Application.Abstractions.Messaging;
using Siga.Domain.Common;
using Siga.Domain.Sales;

namespace Siga.Application.Features.Sales.GetSalesDashboard;

/// <summary>
/// Ventas = Factura + Remisión + ingresos bancarios (MovimientoBanco Tipo 'I'), igual que el ERP.
/// Excluye documentos cancelados y liga el banco al centro por CuentasBancarias.CentroCostos (ADR-007).
/// </summary>
internal sealed class GetSalesDashboardQueryHandler(
    IApplicationDbContext db,
    IOptions<SalesDashboardOptions> options,
    TimeProvider clock) : IQueryHandler<GetSalesDashboardQuery, SalesDashboardResponse>
{
    private const int MonthsPerYear = 12;
    private const string UnknownCostCenterName = "Centro sin catálogo";

    public async Task<Result<SalesDashboardResponse>> Handle(GetSalesDashboardQuery query, CancellationToken ct)
    {
        var settings = options.Value;
        var excluded = settings.ExcludedStatuses;
        var year = query.Year;
        var start = new DateOnly(year - 1, 1, 1);
        var end = new DateOnly(year + 1, 1, 1);

        var invoices = await db.SalesInvoices.AsNoTracking()
            .Where(f => f.Date >= start && f.Date < end && (f.Status == null || !excluded.Contains(f.Status)))
            .GroupBy(f => new { f.CostCenterId, f.Date!.Value.Year, f.Date.Value.Month })
            .Select(g => new AmountRow(g.Key.CostCenterId, g.Key.Year, g.Key.Month, g.Sum(f => f.Total)))
            .ToListAsync(ct);

        var deliveryNotes = await db.DeliveryNotes.AsNoTracking()
            .Where(r => r.Date >= start && r.Date < end && (r.Status == null || !excluded.Contains(r.Status)))
            .GroupBy(r => new { r.CostCenterId, r.Date!.Value.Year, r.Date.Value.Month })
            .Select(g => new AmountRow(g.Key.CostCenterId, g.Key.Year, g.Key.Month, g.Sum(r => r.Total ?? 0m)))
            .ToListAsync(ct);

        var bankIncome = await (
                from m in db.BankMovements.AsNoTracking()
                join a in db.BankAccounts.AsNoTracking() on m.BankAccountId equals a.Id into accounts
                from a in accounts.DefaultIfEmpty()
                where m.Type == BankMovement.IncomeType && m.Date >= start && m.Date < end
                select new { CostCenterId = a != null ? a.CostCenterId : null, m.Date, m.Amount })
            .GroupBy(x => new { x.CostCenterId, x.Date.Year, x.Date.Month })
            .Select(g => new AmountRow(g.Key.CostCenterId, g.Key.Year, g.Key.Month, g.Sum(x => x.Amount)))
            .ToListAsync(ct);

        var rows = invoices.Concat(deliveryNotes).Concat(bankIncome).ToList();

        var centerIds = rows.Where(r => r.CostCenterId.HasValue).Select(r => r.CostCenterId!.Value).Distinct().ToList();
        var names = await db.CostCenters.AsNoTracking()
            .Where(c => centerIds.Contains(c.Id))
            .Select(c => new { c.Id, c.Name })
            .ToDictionaryAsync(c => c.Id, c => c.Name, ct);

        var costCenters = rows
            .Where(r => r.CostCenterId.HasValue)
            .GroupBy(r => r.CostCenterId!.Value)
            .Select(g =>
            {
                var name = names.GetValueOrDefault(g.Key);
                return new CostCenterSalesResponse(
                    g.Key.ToString(CultureInfo.InvariantCulture),
                    string.IsNullOrWhiteSpace(name) ? UnknownCostCenterName : name.Trim(),
                    ToMonths(g, year),
                    ToMonths(g, year - 1));
            })
            .OrderByDescending(c => c.Months.Sum())
            .ThenBy(c => c.Name, StringComparer.Ordinal)
            .ToList();

        var unassignedRows = rows.Where(r => !r.CostCenterId.HasValue).ToList();
        var unassigned = unassignedRows.Count == 0
            ? null
            : new MonthlyAmountsResponse(ToMonths(unassignedRows, year), ToMonths(unassignedRows, year - 1));

        var availableYears = await GetAvailableYearsAsync(ct);

        return new SalesDashboardResponse(
            year, settings.Currency, clock.GetUtcNow(), availableYears, costCenters, unassigned);
    }

    /// <summary>Rango continuo de años con información (incluye siempre el actual), como el ERP.</summary>
    private async Task<IReadOnlyList<int>> GetAvailableYearsAsync(CancellationToken ct)
    {
        var years = db.SalesInvoices.Where(f => f.Date != null).Select(f => f.Date!.Value.Year)
            .Concat(db.DeliveryNotes.Where(r => r.Date != null).Select(r => r.Date!.Value.Year))
            .Concat(db.BankMovements.Where(m => m.Type == BankMovement.IncomeType).Select(m => m.Date.Year));

        var currentYear = clock.GetUtcNow().Year;
        var first = await years.Select(y => (int?)y).MinAsync(ct) ?? currentYear;
        var last = await years.Select(y => (int?)y).MaxAsync(ct) ?? currentYear;

        first = Math.Max(GetSalesDashboardQuery.MinYear, Math.Min(first, currentYear));
        last = Math.Min(currentYear + 1, Math.Max(last, currentYear));

        return Enumerable.Range(first, last - first + 1).ToList();
    }

    private static decimal[] ToMonths(IEnumerable<AmountRow> rows, int year)
    {
        var months = new decimal[MonthsPerYear];
        foreach (var row in rows.Where(r => r.Year == year))
            months[row.Month - 1] += row.Amount;
        return months;
    }

    private sealed record AmountRow(int? CostCenterId, int Year, int Month, decimal Amount);
}
