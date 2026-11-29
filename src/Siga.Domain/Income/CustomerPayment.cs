namespace Siga.Domain.Income;

/// <summary>Cobro a cliente del sistema de escritorio (dbo.Cobros). Solo lectura para la API.</summary>
/// <remarks>Un cobro cancelado se registra con <see cref="Amount"/> en cero (ADR-008).</remarks>
public sealed class CustomerPayment
{
    /// <summary>Valor de <see cref="ConceptType"/> cuando el cobro paga una factura (<see cref="ConceptId"/> = Factura.Folio).</summary>
    public const string InvoiceConcept = "Factura";

    /// <summary>Valor de <see cref="ConceptType"/> cuando el cobro paga una remisión (<see cref="ConceptId"/> = Remision.Folio).</summary>
    public const string DeliveryNoteConcept = "Remision";

    private CustomerPayment() { }

    public int Folio { get; private set; }
    public DateOnly? Date { get; private set; }
    public string? PaymentMethod { get; private set; }
    public decimal? Amount { get; private set; }
    public decimal? Surcharge { get; private set; }
    public decimal? Discount { get; private set; }
    public int? BankAccountId { get; private set; }
    public string? ConceptType { get; private set; }
    public int? ConceptId { get; private set; }
}
