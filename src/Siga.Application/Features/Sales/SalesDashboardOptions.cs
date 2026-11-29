using System.ComponentModel.DataAnnotations;

namespace Siga.Application.Features.Sales;

public sealed class SalesDashboardOptions
{
    public const string SectionName = "SalesDashboard";

    /// <summary>Valores de Factura.Estatus / Remision.Estatus que NO se suman (documentos cancelados).</summary>
#pragma warning disable CA1819 // AJUSTE: arreglo requerido por el binder de configuración
    public string[] ExcludedStatuses { get; init; } = [];
#pragma warning restore CA1819

    /// <summary>Moneda en que se reportan los importes (no se convierte divisa, ver ADR-007).</summary>
    [Required, StringLength(3, MinimumLength = 3)]
    public string Currency { get; init; } = "MXN";
}
