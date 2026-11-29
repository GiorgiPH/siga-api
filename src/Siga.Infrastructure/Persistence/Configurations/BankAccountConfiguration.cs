using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Siga.Domain.Sales;

namespace Siga.Infrastructure.Persistence.Configurations;

internal sealed class BankAccountConfiguration : IEntityTypeConfiguration<BankAccount>
{
    public void Configure(EntityTypeBuilder<BankAccount> builder)
    {
        // Tabla del sistema de escritorio: NUNCA se crea ni modifica por migraciones. Solo columnas necesarias.
        builder.ToTable("CuentasBancarias", "dbo", t => t.ExcludeFromMigrations());
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("Clave").ValueGeneratedNever();
        builder.Property(a => a.Name).HasColumnName("Nombre").HasMaxLength(100).IsUnicode(false);
        builder.Property(a => a.AccountNumber).HasColumnName("Cuenta").HasMaxLength(200).IsUnicode(false);
        builder.Property(a => a.CostCenterId).HasColumnName("CentroCostos");
    }
}
