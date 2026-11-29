using Microsoft.EntityFrameworkCore;
using Siga.Application.Abstractions.Data;
using Siga.Domain.Income;
using Siga.Domain.Sales;
using Siga.Domain.Users;

namespace Siga.Infrastructure.Persistence;

public sealed class SigaDbContext(DbContextOptions<SigaDbContext> options) : DbContext(options), IApplicationDbContext
{
    public DbSet<SystemUser> SystemUsers => Set<SystemUser>();
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AccessLog> AccessLogs => Set<AccessLog>();
    public DbSet<SalesInvoice> SalesInvoices => Set<SalesInvoice>();
    public DbSet<DeliveryNote> DeliveryNotes => Set<DeliveryNote>();
    public DbSet<BankMovement> BankMovements => Set<BankMovement>();
    public DbSet<BankAccount> BankAccounts => Set<BankAccount>();
    public DbSet<CostCenter> CostCenters => Set<CostCenter>();
    public DbSet<CustomerPayment> CustomerPayments => Set<CustomerPayment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SigaDbContext).Assembly);
}
