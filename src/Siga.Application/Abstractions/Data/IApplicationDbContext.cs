using Microsoft.EntityFrameworkCore;
using Siga.Domain.Income;
using Siga.Domain.Sales;
using Siga.Domain.Users;

namespace Siga.Application.Abstractions.Data;

public interface IApplicationDbContext
{
    DbSet<SystemUser> SystemUsers { get; }
    DbSet<AppUser> AppUsers { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<AccessLog> AccessLogs { get; }

    // Tablas del sistema de escritorio (solo lectura)
    DbSet<SalesInvoice> SalesInvoices { get; }
    DbSet<DeliveryNote> DeliveryNotes { get; }
    DbSet<BankMovement> BankMovements { get; }
    DbSet<BankAccount> BankAccounts { get; }
    DbSet<CostCenter> CostCenters { get; }
    DbSet<CustomerPayment> CustomerPayments { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
