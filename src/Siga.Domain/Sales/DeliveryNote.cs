namespace Siga.Domain.Sales;

/// <summary>Remisión de venta del sistema de escritorio (dbo.Remision). Solo lectura para la API.</summary>
public sealed class DeliveryNote
{
    private DeliveryNote() { }

    public int Folio { get; private set; }
    public DateOnly? Date { get; private set; }
    public string? Status { get; private set; }
    public decimal? Total { get; private set; }

    /// <summary>Importe pendiente de cobro.</summary>
    public decimal? Balance { get; private set; }
    public int? CostCenterId { get; private set; }
}
