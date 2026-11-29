using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Siga.Domain.Sales;

namespace Siga.Infrastructure.Persistence.Configurations;

internal sealed class SalesInvoiceConfiguration : IEntityTypeConfiguration<SalesInvoice>
{
    public void Configure(EntityTypeBuilder<SalesInvoice> builder)
    {
        // Tabla del sistema de escritorio: NUNCA se crea ni modifica por migraciones. Solo columnas necesarias.
        builder.ToTable("Factura", "dbo", t => t.ExcludeFromMigrations());
        builder.HasKey(f => f.Folio);
        builder.Property(f => f.Folio).HasColumnName("Folio").ValueGeneratedNever();
        builder.Property(f => f.Date).HasColumnName("Fecha").HasColumnType("date");
        builder.Property(f => f.Status).HasColumnName("Estatus").HasMaxLength(10).IsUnicode(false);
        builder.Property(f => f.Total).HasColumnName("Total").HasPrecision(18, 2);
        builder.Property(f => f.Balance).HasColumnName("Saldo").HasPrecision(18, 2);
        builder.Property(f => f.CostCenterId).HasColumnName("CentroCostos");
    }
}
