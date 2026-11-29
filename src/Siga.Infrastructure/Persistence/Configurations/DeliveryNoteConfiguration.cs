using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Siga.Domain.Sales;

namespace Siga.Infrastructure.Persistence.Configurations;

internal sealed class DeliveryNoteConfiguration : IEntityTypeConfiguration<DeliveryNote>
{
    public void Configure(EntityTypeBuilder<DeliveryNote> builder)
    {
        // Tabla del sistema de escritorio: NUNCA se crea ni modifica por migraciones. Solo columnas necesarias.
        builder.ToTable("Remision", "dbo", t => t.ExcludeFromMigrations());
        builder.HasKey(r => r.Folio);
        builder.Property(r => r.Folio).HasColumnName("Folio").ValueGeneratedNever();
        builder.Property(r => r.Date).HasColumnName("Fecha").HasColumnType("date");
        builder.Property(r => r.Status).HasColumnName("Estatus").HasMaxLength(10).IsUnicode(false);
        builder.Property(r => r.Total).HasColumnName("Total").HasPrecision(18, 2);
        builder.Property(r => r.Balance).HasColumnName("Saldo").HasPrecision(18, 2);
        builder.Property(r => r.CostCenterId).HasColumnName("CentroCostos");
    }
}
