namespace Siga.Domain.Sales;

/// <summary>Factura de venta del sistema de escritorio (dbo.Factura). Solo lectura para la API.</summary>
public sealed class SalesInvoice
{
    private SalesInvoice() { }

    public int Folio { get; private set; }
    public DateOnly? Date { get; private set; }
    public string? Status { get; private set; }
    public decimal Total { get; private set; }

    /// <summary>Importe pendiente de cobro.</summary>
    public decimal Balance { get; private set; }
    public int? CostCenterId { get; private set; }
}
