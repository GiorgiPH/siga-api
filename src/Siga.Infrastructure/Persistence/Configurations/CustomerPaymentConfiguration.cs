using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Siga.Domain.Income;

namespace Siga.Infrastructure.Persistence.Configurations;

internal sealed class CustomerPaymentConfiguration : IEntityTypeConfiguration<CustomerPayment>
{
    public void Configure(EntityTypeBuilder<CustomerPayment> builder)
    {
        // Tabla del sistema de escritorio: NUNCA se crea ni modifica por migraciones. Solo columnas necesarias.
        builder.ToTable("Cobros", "dbo", t => t.ExcludeFromMigrations());
        builder.HasKey(c => c.Folio);
        builder.Property(c => c.Folio).HasColumnName("Folio").ValueGeneratedNever();
        builder.Property(c => c.Date).HasColumnName("Fecha").HasColumnType("date");
        builder.Property(c => c.PaymentMethod).HasColumnName("FormaPago").HasMaxLength(50).IsUnicode(false);
        builder.Property(c => c.Amount).HasColumnName("Pago").HasPrecision(18, 2);
        builder.Property(c => c.Surcharge).HasColumnName("Recargo").HasPrecision(18, 2);
        builder.Property(c => c.Discount).HasColumnName("DescuentoPago").HasPrecision(18, 2);
        builder.Property(c => c.BankAccountId).HasColumnName("CuentaBancaria");
        builder.Property(c => c.ConceptType).HasColumnName("TipoConcepto").HasMaxLength(30).IsUnicode(false);
        builder.Property(c => c.ConceptId).HasColumnName("ConceptoId");
    }
}
