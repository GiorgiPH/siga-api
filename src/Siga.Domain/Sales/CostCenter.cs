namespace Siga.Domain.Sales;

/// <summary>Centro de costos del sistema de escritorio (dbo.CentroCostos). Solo lectura para la API.</summary>
public sealed class CostCenter
{
    private CostCenter() { }

    public int Id { get; private set; }
    public string? Name { get; private set; }
}
