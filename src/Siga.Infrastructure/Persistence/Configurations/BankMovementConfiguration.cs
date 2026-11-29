using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Siga.Domain.Sales;

namespace Siga.Infrastructure.Persistence.Configurations;

internal sealed class BankMovementConfiguration : IEntityTypeConfiguration<BankMovement>
{
    public void Configure(EntityTypeBuilder<BankMovement> builder)
    {
        // Tabla del sistema de escritorio: NUNCA se crea ni modifica por migraciones. Solo columnas necesarias.
        builder.ToTable("MovimientoBanco", "dbo", t => t.ExcludeFromMigrations());
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnName("IdMovimiento");
        builder.Property(m => m.Date).HasColumnName("Fecha").HasColumnType("date");
        builder.Property(m => m.BankAccountId).HasColumnName("ClaveCuentaBancaria");
        builder.Property(m => m.Type).HasColumnName("Tipo").HasMaxLength(1).IsFixedLength().IsUnicode(false);
        builder.Property(m => m.Amount).HasColumnName("Importe").HasPrecision(18, 2);
    }
}
