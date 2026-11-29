using System.ComponentModel.DataAnnotations;

namespace Siga.Application.Features.Income;

public sealed class IncomeDashboardOptions
{
    public const string SectionName = "IncomeDashboard";

    /// <summary>Moneda en que se reportan los importes (no se convierte divisa, ver ADR-008).</summary>
    [Required, StringLength(3, MinimumLength = 3)]
    public string Currency { get; init; } = "MXN";
}
