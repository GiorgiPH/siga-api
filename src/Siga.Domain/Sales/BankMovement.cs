namespace Siga.Domain.Sales;

/// <summary>Movimiento bancario del sistema de escritorio (dbo.MovimientoBanco). Solo lectura para la API.</summary>
public sealed class BankMovement
{
    /// <summary>Valor de <see cref="Type"/> para un ingreso.</summary>
    public const string IncomeType = "I";

    /// <summary>Valor de <see cref="Type"/> para un egreso.</summary>
    public const string ExpenseType = "E";

    private BankMovement() { }

    public int Id { get; private set; }
    public DateOnly Date { get; private set; }
    public int BankAccountId { get; private set; }
    public string Type { get; private set; } = default!;
    public decimal Amount { get; private set; }
}
