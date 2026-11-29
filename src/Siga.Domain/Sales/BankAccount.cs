namespace Siga.Domain.Sales;

/// <summary>Cuenta bancaria del sistema de escritorio (dbo.CuentasBancarias). Solo lectura para la API.</summary>
public sealed class BankAccount
{
    private BankAccount() { }

    public int Id { get; private set; }
    public string? Name { get; private set; }

    /// <summary>Número de cuenta completo: nunca se expone, solo enmascarado.</summary>
    public string? AccountNumber { get; private set; }

    public int? CostCenterId { get; private set; }
}
