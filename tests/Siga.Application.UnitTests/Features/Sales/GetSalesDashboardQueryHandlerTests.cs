using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Siga.Application.Features.Sales;
using Siga.Application.Features.Sales.GetSalesDashboard;
using Siga.Application.UnitTests.TestSupport;
using Siga.Domain.Sales;

namespace Siga.Application.UnitTests.Features.Sales;

public sealed class GetSalesDashboardQueryHandlerTests : IDisposable
{
    private readonly TestDbContext _db = TestDbContext.Create();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 11, 15, 18, 30, 0, TimeSpan.Zero));

    public void Dispose() => _db.Dispose();

    private GetSalesDashboardQueryHandler Handler() => new(
        _db,
        Options.Create(new SalesDashboardOptions { ExcludedStatuses = ["CANCELADA"], Currency = "MXN" }),
        _clock);

    private async Task<SalesDashboardResponse> Run(int year)
    {
        var result = await Handler().Handle(new GetSalesDashboardQuery(year), CancellationToken.None);
        result.IsSuccess.ShouldBeTrue();
        return result.Value;
    }

    [Fact]
    public async Task Handle_InvoicesDeliveryNotesAndBankIncome_SumsByMonthAndCostCenter()
    {
        _db.SeedCostCenter(1, "ARKOS");
        _db.SeedBankAccount(10, 1);
        _db.SeedInvoice(1, new DateOnly(2026, 3, 5), 1000m, 1);
        _db.SeedDeliveryNote(1, new DateOnly(2026, 3, 20), 500m, 1);
        _db.SeedBankMovement(1, new DateOnly(2026, 3, 28), 10, BankMovement.IncomeType, 250m);
        _db.SeedInvoice(2, new DateOnly(2025, 3, 1), 700m, 1);

        var dashboard = await Run(2026);

        dashboard.Year.ShouldBe(2026);
        dashboard.Currency.ShouldBe("MXN");
        dashboard.GeneratedAt.ShouldBe(_clock.GetUtcNow());
        var center = dashboard.CostCenters.ShouldHaveSingleItem();
        center.Code.ShouldBe("1");
        center.Name.ShouldBe("ARKOS");
        center.Months.Count.ShouldBe(12);
        center.Months[2].ShouldBe(1750m);
        center.Months.Sum().ShouldBe(1750m);
        center.PreviousMonths[2].ShouldBe(700m);
        dashboard.Unassigned.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_CancelledDocuments_AreExcluded()
    {
        _db.SeedCostCenter(1, "ARKOS");
        _db.SeedInvoice(1, new DateOnly(2026, 1, 10), 1000m, 1);
        _db.SeedInvoice(2, new DateOnly(2026, 1, 11), 9999m, 1, status: "CANCELADA");
        _db.SeedDeliveryNote(1, new DateOnly(2026, 1, 12), 8888m, 1, status: "CANCELADA");
        _db.SeedDeliveryNote(2, new DateOnly(2026, 1, 13), 100m, 1, status: null);

        var dashboard = await Run(2026);

        dashboard.CostCenters.Single().Months[0].ShouldBe(1100m);
    }

    [Fact]
    public async Task Handle_BankExpensesAndOtherYears_AreIgnored()
    {
        _db.SeedCostCenter(1, "ARKOS");
        _db.SeedBankAccount(10, 1);
        _db.SeedBankMovement(1, new DateOnly(2026, 5, 1), 10, BankMovement.ExpenseType, 300m);
        _db.SeedInvoice(1, new DateOnly(2024, 5, 1), 400m, 1);

        var dashboard = await Run(2026);

        dashboard.CostCenters.ShouldBeEmpty();
        dashboard.Unassigned.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_WithoutCostCenter_GoesToUnassigned()
    {
        _db.SeedBankAccount(20, null);
        _db.SeedInvoice(1, new DateOnly(2026, 2, 1), 100m, null);
        _db.SeedBankMovement(1, new DateOnly(2026, 2, 2), 20, BankMovement.IncomeType, 50m);
        _db.SeedBankMovement(2, new DateOnly(2025, 6, 2), 99, BankMovement.IncomeType, 30m); // cuenta inexistente

        var dashboard = await Run(2026);

        dashboard.CostCenters.ShouldBeEmpty();
        dashboard.Unassigned.ShouldNotBeNull();
        dashboard.Unassigned.Months[1].ShouldBe(150m);
        dashboard.Unassigned.PreviousMonths[5].ShouldBe(30m);
    }

    [Fact]
    public async Task Handle_CostCenters_OrderedByYearTotalDescending_AndUnknownNameHasFallback()
    {
        _db.SeedCostCenter(1, "ARKOS");
        _db.SeedInvoice(1, new DateOnly(2026, 1, 1), 100m, 1);
        _db.SeedInvoice(2, new DateOnly(2026, 1, 1), 900m, 7);

        var dashboard = await Run(2026);

        dashboard.CostCenters.Select(c => c.Code).ShouldBe(["7", "1"]);
        dashboard.CostCenters[0].Name.ShouldBe("Centro sin catálogo");
    }

    [Fact]
    public async Task Handle_NoData_ReturnsEmptyAndCurrentYearAvailable()
    {
        var dashboard = await Run(2026);

        dashboard.CostCenters.ShouldBeEmpty();
        dashboard.Unassigned.ShouldBeNull();
        dashboard.AvailableYears.ShouldBe([2026]);
    }

    [Fact]
    public async Task Handle_AvailableYears_IsContinuousRangeFromFirstDataYearToCurrent()
    {
        _db.SeedInvoice(1, new DateOnly(2023, 4, 1), 10m, null);
        _db.SeedBankAccount(10, null);
        _db.SeedBankMovement(1, new DateOnly(2019, 4, 1), 10, BankMovement.ExpenseType, 10m); // egreso: no cuenta

        var dashboard = await Run(2026);

        dashboard.AvailableYears.ShouldBe([2023, 2024, 2025, 2026]);
    }
}
