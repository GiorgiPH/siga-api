using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Siga.Application.Features.Income;
using Siga.Application.Features.Income.GetIncomeDashboard;
using Siga.Application.Features.Sales;
using Siga.Application.UnitTests.TestSupport;
using Siga.Domain.Income;

namespace Siga.Application.UnitTests.Features.Income;

public sealed class GetIncomeDashboardQueryHandlerTests : IDisposable
{
    private const string Cash = "Efectivo";
    private const string Transfer = "Transferencia Electrónica de Fondos";

    private readonly TestDbContext _db = TestDbContext.Create();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 11, 15, 18, 30, 0, TimeSpan.Zero));

    public void Dispose() => _db.Dispose();

    private GetIncomeDashboardQueryHandler Handler() => new(
        _db,
        Options.Create(new IncomeDashboardOptions { Currency = "MXN" }),
        Options.Create(new SalesDashboardOptions { ExcludedStatuses = ["CANCELADA"], Currency = "MXN" }),
        _clock);

    private async Task<IncomeDashboardResponse> Run(int year)
    {
        var result = await Handler().Handle(new GetIncomeDashboardQuery(year), CancellationToken.None);
        result.IsSuccess.ShouldBeTrue();
        return result.Value;
    }

    [Fact]
    public async Task Handle_PaymentsOfInvoicesAndDeliveryNotes_SumByMonthAndDocumentCostCenter()
    {
        _db.SeedCostCenter(1, "ARKOS");
        _db.SeedInvoice(100, new DateOnly(2026, 1, 10), 1000m, 1);
        _db.SeedDeliveryNote(200, new DateOnly(2026, 1, 12), 500m, 1);
        _db.SeedCustomerPayment(1, new DateOnly(2026, 3, 5), 600m, CustomerPayment.InvoiceConcept, 100);
        _db.SeedCustomerPayment(2, new DateOnly(2026, 3, 9), 400m, CustomerPayment.InvoiceConcept, 100);
        _db.SeedCustomerPayment(3, new DateOnly(2026, 4, 1), 500m, CustomerPayment.DeliveryNoteConcept, 200);
        _db.SeedCustomerPayment(4, new DateOnly(2025, 3, 1), 70m, CustomerPayment.InvoiceConcept, 100);

        var dashboard = await Run(2026);

        dashboard.Year.ShouldBe(2026);
        dashboard.Currency.ShouldBe("MXN");
        dashboard.GeneratedAt.ShouldBe(_clock.GetUtcNow());
        var center = dashboard.CostCenters.ShouldHaveSingleItem();
        center.Code.ShouldBe("1");
        center.Name.ShouldBe("ARKOS");
        center.Months.Count.ShouldBe(12);
        center.Months[2].ShouldBe(1000m);
        center.Months[3].ShouldBe(500m);
        center.PreviousMonths[2].ShouldBe(70m);
        dashboard.Unassigned.ShouldBeNull();
        dashboard.Summary.CollectionCount.ShouldBe(3);
    }

    [Fact]
    public async Task Handle_CancelledPaymentsWithZeroAmount_AreExcluded()
    {
        _db.SeedCostCenter(1, "ARKOS");
        _db.SeedInvoice(100, new DateOnly(2026, 1, 10), 1000m, 1);
        _db.SeedCustomerPayment(1, new DateOnly(2026, 2, 1), 0m, CustomerPayment.InvoiceConcept, 100, paymentMethod: Cash);
        _db.SeedCustomerPayment(2, new DateOnly(2026, 2, 2), null, CustomerPayment.InvoiceConcept, 100);
        _db.SeedCustomerPayment(3, new DateOnly(2026, 2, 3), 250m, CustomerPayment.InvoiceConcept, 100, paymentMethod: Cash);

        var dashboard = await Run(2026);

        dashboard.CostCenters.Single().Months[1].ShouldBe(250m);
        dashboard.Summary.CollectionCount.ShouldBe(1);
        dashboard.PaymentMethods.Single().Amount.ShouldBe(250m);
    }

    [Fact]
    public async Task Handle_PaymentWithoutDocumentOrCostCenter_GoesToUnassigned()
    {
        _db.SeedInvoice(100, new DateOnly(2026, 1, 10), 1000m, costCenter: null);
        _db.SeedCustomerPayment(1, new DateOnly(2026, 5, 1), 100m, CustomerPayment.InvoiceConcept, 100);
        _db.SeedCustomerPayment(2, new DateOnly(2026, 5, 2), 40m, CustomerPayment.InvoiceConcept, 999);  // folio inexistente
        _db.SeedCustomerPayment(3, new DateOnly(2026, 5, 3), 10m);                                       // sin concepto

        var dashboard = await Run(2026);

        dashboard.CostCenters.ShouldBeEmpty();
        dashboard.Unassigned.ShouldNotBeNull();
        dashboard.Unassigned.Months[4].ShouldBe(150m);
    }

    [Fact]
    public async Task Handle_ConceptTypeSelectsTheRightDocument_WhenFoliosRepeat()
    {
        _db.SeedCostCenter(1, "ARKOS");
        _db.SeedCostCenter(2, "BOMBAS");
        _db.SeedInvoice(5, new DateOnly(2026, 1, 1), 100m, 1);
        _db.SeedDeliveryNote(5, new DateOnly(2026, 1, 1), 100m, 2);
        _db.SeedCustomerPayment(1, new DateOnly(2026, 6, 1), 80m, CustomerPayment.DeliveryNoteConcept, 5);

        var dashboard = await Run(2026);

        var center = dashboard.CostCenters.ShouldHaveSingleItem();
        center.Name.ShouldBe("BOMBAS");
        center.Months[5].ShouldBe(80m);
    }

    [Fact]
    public async Task Handle_BankAccounts_RankedAndMaskedWithPreviousYear()
    {
        _db.SeedBankAccount(10, null, " BANCO OPERACION ", "0123 4567 8901 2345");
        _db.SeedBankAccount(20, null, null, null);
        _db.SeedCustomerPayment(1, new DateOnly(2026, 1, 5), 300m, bankAccount: 10);
        _db.SeedCustomerPayment(2, new DateOnly(2026, 1, 6), 900m, bankAccount: 20);
        _db.SeedCustomerPayment(3, new DateOnly(2025, 1, 6), 50m, bankAccount: 10);
        _db.SeedCustomerPayment(4, new DateOnly(2026, 1, 7), 5m);

        var dashboard = await Run(2026);

        dashboard.BankAccounts.Select(a => a.Code).ShouldBe(["20", "10", null]);
        var operation = dashboard.BankAccounts[1];
        operation.Name.ShouldBe("BANCO OPERACION");
        operation.Detail.ShouldBe("****2345");
        operation.Amount.ShouldBe(300m);
        operation.PreviousAmount.ShouldBe(50m);
        dashboard.BankAccounts[0].Name.ShouldBe("Cuenta sin nombre");
        dashboard.BankAccounts[0].Detail.ShouldBeNull();
        dashboard.BankAccounts[2].Name.ShouldBe("Sin cuenta bancaria");
    }

    [Fact]
    public async Task Handle_PaymentMethods_GroupedByTrimmedText()
    {
        _db.SeedCustomerPayment(1, new DateOnly(2026, 1, 5), 100m, paymentMethod: Cash);
        _db.SeedCustomerPayment(2, new DateOnly(2026, 1, 6), 50m, paymentMethod: Cash + " ");
        _db.SeedCustomerPayment(3, new DateOnly(2026, 1, 7), 400m, paymentMethod: Transfer);
        _db.SeedCustomerPayment(4, new DateOnly(2026, 1, 8), 1m, paymentMethod: "  ");

        var dashboard = await Run(2026);

        dashboard.PaymentMethods.Select(m => m.Name).ShouldBe([Transfer, Cash, "Sin forma de pago"]);
        dashboard.PaymentMethods[1].Amount.ShouldBe(150m);
        dashboard.PaymentMethods[2].Code.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Summary_HasSurchargesDiscountsBilledAndReceivable()
    {
        _db.SeedInvoice(1, new DateOnly(2026, 2, 1), 1000m, null, balance: 400m);
        _db.SeedInvoice(2, new DateOnly(2026, 2, 2), 9999m, null, status: "CANCELADA", balance: 9999m);
        _db.SeedInvoice(3, new DateOnly(2024, 2, 2), 300m, null, balance: 300m);   // cartera de otros años sí cuenta
        _db.SeedInvoice(4, new DateOnly(2025, 2, 2), 700m, null, balance: 0m);
        _db.SeedDeliveryNote(1, new DateOnly(2026, 3, 1), 500m, null, status: null, balance: 100m);
        _db.SeedDeliveryNote(2, new DateOnly(2026, 3, 2), 200m, null, balance: null);
        _db.SeedCustomerPayment(1, new DateOnly(2026, 2, 10), 600m, surcharge: 20m, discount: 5m);
        _db.SeedCustomerPayment(2, new DateOnly(2025, 2, 10), 700m, surcharge: 99m);

        var summary = (await Run(2026)).Summary;

        summary.CollectionCount.ShouldBe(1);
        summary.Surcharges.ShouldBe(20m);
        summary.Discounts.ShouldBe(5m);
        summary.BilledTotal.ShouldBe(1700m);
        summary.ReceivableBalance.ShouldBe(800m);
        summary.ReceivableDocuments.ShouldBe(3);
    }

    [Fact]
    public async Task Handle_NoData_ReturnsEmptyAndCurrentYearAvailable()
    {
        var dashboard = await Run(2026);

        dashboard.CostCenters.ShouldBeEmpty();
        dashboard.Unassigned.ShouldBeNull();
        dashboard.BankAccounts.ShouldBeEmpty();
        dashboard.PaymentMethods.ShouldBeEmpty();
        dashboard.Summary.ShouldBe(new IncomeSummaryResponse(0, 0m, 0m, 0m, 0m, 0));
        dashboard.AvailableYears.ShouldBe([2026]);
    }

    [Fact]
    public async Task Handle_AvailableYears_IgnoresCancelledPayments()
    {
        _db.SeedCustomerPayment(1, new DateOnly(2023, 4, 1), 10m);
        _db.SeedCustomerPayment(2, new DateOnly(2019, 4, 1), 0m);

        var dashboard = await Run(2026);

        dashboard.AvailableYears.ShouldBe([2023, 2024, 2025, 2026]);
    }
}
