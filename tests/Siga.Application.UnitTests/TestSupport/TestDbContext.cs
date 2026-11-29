using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Siga.Application.Abstractions.Data;
using Siga.Domain.Income;
using Siga.Domain.Sales;
using Siga.Domain.Users;

namespace Siga.Application.UnitTests.TestSupport;

/// <summary>DbContext en memoria para probar handlers sin SQL Server.</summary>
public sealed class TestDbContext(DbContextOptions<TestDbContext> options) : DbContext(options), IApplicationDbContext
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

    public static TestDbContext Create() => new(new DbContextOptionsBuilder<TestDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SystemUser>().HasKey(u => u.UserName);
        modelBuilder.Entity<AppUser>().HasKey(a => a.UserName);
        modelBuilder.Entity<AppUser>().Ignore(a => a.RowVersion);
        modelBuilder.Entity<RefreshToken>().HasKey(t => t.Id);
        modelBuilder.Entity<AccessLog>().HasKey(l => l.Id);
        modelBuilder.Entity<SalesInvoice>().HasKey(f => f.Folio);
        modelBuilder.Entity<DeliveryNote>().HasKey(r => r.Folio);
        modelBuilder.Entity<BankMovement>().HasKey(m => m.Id);
        modelBuilder.Entity<BankAccount>().HasKey(a => a.Id);
        modelBuilder.Entity<CostCenter>().HasKey(c => c.Id);
        modelBuilder.Entity<CustomerPayment>().HasKey(c => c.Folio);
    }

    /// <summary>Inserta un usuario en la "tabla legada" (la entidad no tiene constructor público).</summary>
    public void SeedSystemUser(string userName, string? password, string? status = "ACTIVO",
        string? name = "Juan Pérez", string? userType = "VENDEDOR")
    {
        var user = (SystemUser)Activator.CreateInstance(typeof(SystemUser), nonPublic: true)!;
        Set(user, nameof(SystemUser.UserName), userName);
        Set(user, nameof(SystemUser.LegacyPassword), password);
        Set(user, nameof(SystemUser.Name), name);
        Set(user, nameof(SystemUser.UserType), userType);
        Set(user, nameof(SystemUser.Status), status);
        SystemUsers.Add(user);
        SaveChanges();
        ChangeTracker.Clear();
    }

    public void SeedInvoice(int folio, DateOnly date, decimal total, int? costCenter, string? status = "PAGADA",
        decimal balance = 0m) =>
        SeedLegacy<SalesInvoice>(
            (nameof(SalesInvoice.Folio), folio), (nameof(SalesInvoice.Date), date), (nameof(SalesInvoice.Total), total),
            (nameof(SalesInvoice.CostCenterId), costCenter), (nameof(SalesInvoice.Status), status),
            (nameof(SalesInvoice.Balance), balance));

    public void SeedDeliveryNote(int folio, DateOnly date, decimal? total, int? costCenter, string? status = "PAGADA",
        decimal? balance = null) =>
        SeedLegacy<DeliveryNote>(
            (nameof(DeliveryNote.Folio), folio), (nameof(DeliveryNote.Date), date), (nameof(DeliveryNote.Total), total),
            (nameof(DeliveryNote.CostCenterId), costCenter), (nameof(DeliveryNote.Status), status),
            (nameof(DeliveryNote.Balance), balance));

    public void SeedCustomerPayment(int folio, DateOnly? date, decimal? amount, string? conceptType = null, int? conceptId = null,
        int? bankAccount = null, string? paymentMethod = null, decimal? surcharge = null, decimal? discount = null) =>
        SeedLegacy<CustomerPayment>(
            (nameof(CustomerPayment.Folio), folio), (nameof(CustomerPayment.Date), date), (nameof(CustomerPayment.Amount), amount),
            (nameof(CustomerPayment.ConceptType), conceptType), (nameof(CustomerPayment.ConceptId), conceptId),
            (nameof(CustomerPayment.BankAccountId), bankAccount), (nameof(CustomerPayment.PaymentMethod), paymentMethod),
            (nameof(CustomerPayment.Surcharge), surcharge), (nameof(CustomerPayment.Discount), discount));

    public void SeedBankMovement(int id, DateOnly date, int bankAccount, string type, decimal amount) =>
        SeedLegacy<BankMovement>(
            (nameof(BankMovement.Id), id), (nameof(BankMovement.Date), date), (nameof(BankMovement.BankAccountId), bankAccount),
            (nameof(BankMovement.Type), type), (nameof(BankMovement.Amount), amount));

    public void SeedBankAccount(int id, int? costCenter, string? name = null, string? accountNumber = null) =>
        SeedLegacy<BankAccount>(
            (nameof(BankAccount.Id), id), (nameof(BankAccount.CostCenterId), costCenter),
            (nameof(BankAccount.Name), name), (nameof(BankAccount.AccountNumber), accountNumber));

    public void SeedCostCenter(int id, string? name) =>
        SeedLegacy<CostCenter>((nameof(CostCenter.Id), id), (nameof(CostCenter.Name), name));

    /// <summary>Inserta una fila en una "tabla legada" (las entidades no tienen constructor público).</summary>
    private void SeedLegacy<T>(params (string Property, object? Value)[] values) where T : class
    {
        var entity = (T)Activator.CreateInstance(typeof(T), nonPublic: true)!;
        foreach (var (property, value) in values)
            Set(entity, property, value);
        Set<T>().Add(entity);
        SaveChanges();
        ChangeTracker.Clear();
    }

    private static void Set(object target, string property, object? value) =>
        target.GetType().GetProperty(property, BindingFlags.Instance | BindingFlags.Public)!
            .SetValue(target, value);
}
