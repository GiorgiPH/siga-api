using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Siga.Infrastructure.Persistence;
using Testcontainers.MsSql;

namespace Siga.Api.IntegrationTests.Infrastructure;

/// <summary>
/// SQL Server en contenedor (Testcontainers). Crea la BD Administracion, la tabla legada dbo.Usuarios
/// con su DDL original y usuarios de prueba, y luego aplica las migraciones (esquema seguridad).
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    public const string ActiveUser = "jperez";
    public const string ActivePassword = "MiClave123";
    public const string InactiveUser = "inactivo";
    public const string InactivePassword = "Clave1";
    public const string NoPasswordUser = "sinclave";
    public const int SalesYear = 2025;

    private readonly MsSqlContainer _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public string ConnectionString { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using (var master = new SqlConnection(_container.GetConnectionString()))
        {
            await master.OpenAsync();
            await ExecuteAsync(master, "CREATE DATABASE [Administracion];");
        }

        ConnectionString = new SqlConnectionStringBuilder(_container.GetConnectionString())
        {
            InitialCatalog = "Administracion"
        }.ConnectionString;

        await using (var db = new SqlConnection(ConnectionString))
        {
            await db.OpenAsync();
            await ExecuteAsync(db, """
                CREATE TABLE [dbo].[Usuarios](
                    [Usuario]     nvarchar(20)  NOT NULL PRIMARY KEY,
                    [Contraseña]  nvarchar(20)  NULL,
                    [Nombre]      nvarchar(50)  NULL,
                    [TipoUsuario] varchar(20)   NULL,
                    [FechaAlta]   date          NULL,
                    [Estatus]     varchar(10)   NULL,
                    [Nota]        nvarchar(100) NULL,
                    [Foto]        image         NULL
                );
                """);
            await ExecuteAsync(db, $"""
                INSERT INTO dbo.Usuarios (Usuario, [Contraseña], Nombre, TipoUsuario, FechaAlta, Estatus) VALUES
                    (N'{ActiveUser}',     N'{ActivePassword}',   N'Juan Pérez',   'VENDEDOR', '2020-01-01', 'ACTIVO'),
                    (N'{InactiveUser}',   N'{InactivePassword}', N'Usuario Baja', 'VENDEDOR', '2020-01-01', 'BAJA'),
                    (N'{NoPasswordUser}', NULL,                  N'Sin Clave',    'VENDEDOR', '2020-01-01', 'ACTIVO');
                """);
        }

        await using (var db = new SqlConnection(ConnectionString))
        {
            await db.OpenAsync();
            await CreateSalesTablesAsync(db);
        }

        var options = new DbContextOptionsBuilder<SigaDbContext>()
            .UseSqlServer(ConnectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "seguridad"))
            .Options;
        await using var context = new SigaDbContext(options);
        await context.Database.MigrateAsync();
    }

    /// <summary>
    /// Tablas legadas de ventas con su DDL original (solo columnas relevantes y sin FKs a catálogos ajenos)
    /// y datos del año <see cref="SalesYear"/> y el anterior.
    /// </summary>
    private static async Task CreateSalesTablesAsync(SqlConnection db)
    {
        await ExecuteAsync(db, """
            CREATE TABLE [dbo].[CentroCostos](
                [Clave] int NOT NULL PRIMARY KEY, [Nombre] varchar(100) NULL, [Estatus] varchar(50) NULL,
                [CuentaContable] varchar(100) NULL);
            CREATE TABLE [dbo].[CuentasBancarias](
                [Clave] int NOT NULL PRIMARY KEY, [Nombre] varchar(100) NULL, [Estatus] varchar(50) NULL,
                [Cuenta] varchar(200) NULL, [CentroCostos] int NULL REFERENCES [dbo].[CentroCostos]([Clave]));
            CREATE TABLE [dbo].[MovimientoBanco](
                [IdMovimiento] int IDENTITY(1,1) NOT NULL PRIMARY KEY, [Fecha] date NOT NULL,
                [ClaveCuentaBancaria] int NOT NULL REFERENCES [dbo].[CuentasBancarias]([Clave]),
                [Tipo] char(1) NOT NULL CHECK ([Tipo]='E' OR [Tipo]='I'), [IdConcepto] int NOT NULL,
                [Importe] decimal(18,2) NOT NULL CHECK ([Importe]>0), [Descripcion] varchar(250) NULL,
                [FechaRegistro] datetime NOT NULL DEFAULT (getdate()));
            CREATE TABLE [dbo].[Factura](
                [Folio] int NOT NULL PRIMARY KEY, [ClaveDocumento] varchar(10) NULL, [Estatus] varchar(10) NULL,
                [Fecha] date NULL, [ClaveProveedor] int NULL, [Divisa] varchar(10) NULL,
                [TipoCambio] decimal(18,2) NOT NULL DEFAULT 0, [Subtotal] decimal(18,2) NOT NULL DEFAULT 0,
                [Total] decimal(18,2) NOT NULL DEFAULT 0, [Saldo] decimal(18,2) NOT NULL DEFAULT 0, [CentroCostos] int NULL);
            CREATE TABLE [dbo].[Remision](
                [Folio] int NOT NULL PRIMARY KEY, [ClaveDocumento] varchar(10) NULL, [Estatus] varchar(10) NULL,
                [Fecha] date NULL, [ClaveProveedor] int NULL, [Total] decimal(18,2) NULL, [Saldo] decimal(18,2) NULL,
                [CentroCostos] int NULL);
            CREATE TABLE [dbo].[Cobros](
                [Folio] int IDENTITY(1,1) NOT NULL PRIMARY KEY, [IdCliente] int NULL, [Fecha] date NULL,
                [Observaciones] varchar(100) NULL, [FormaPago] varchar(50) NULL, [Pago] decimal(18,2) NULL,
                [CuentaBancaria] int NULL, [Recargo] decimal(18,2) NULL, [DescuentoPago] decimal(18,2) NULL,
                [SaldoRestante] decimal(18,2) NULL, [TipoConcepto] varchar(30) NULL, [ConceptoId] int NULL);
            """);
        await ExecuteAsync(db, """
            INSERT INTO dbo.CentroCostos (Clave, Nombre) VALUES (1, 'ARKOS'), (2, 'BOMBAS');
            INSERT INTO dbo.CuentasBancarias (Clave, Nombre, Cuenta, CentroCostos) VALUES
                (10, 'BANCO 1', '012345678901234567', 2), (20, 'BANCO 2', NULL, NULL);
            INSERT INTO dbo.Factura (Folio, Estatus, Fecha, Total, Saldo, CentroCostos) VALUES
                (1, 'PAGADA',    '2025-03-05', 1000,  400, 1),
                (2, 'CANCELADA', '2025-03-06', 5000, 5000, 1),
                (3, 'PAGADA',    '2024-03-10',  800,    0, 1),
                (4, 'PAGADA',    '2025-01-15',  100,    0, NULL);
            INSERT INTO dbo.Remision (Folio, Estatus, Fecha, Total, Saldo, CentroCostos) VALUES (1, NULL, '2025-03-20', 500, 100, 1);
            INSERT INTO dbo.Cobros (Fecha, FormaPago, Pago, CuentaBancaria, Recargo, TipoConcepto, ConceptoId) VALUES
                ('2025-03-10', 'Efectivo',                            600, 10,   10, 'Factura',  1),
                ('2025-04-02', 'Transferencia Electrónica de Fondos', 400, 20, NULL, 'Remision', 1),
                ('2025-04-03', 'Efectivo',                              0, 10, NULL, 'Factura',  1),
                ('2024-03-01', 'Efectivo',                            800, 10, NULL, 'Factura',  3),
                ('2025-01-20', 'Efectivo',                            100, 10, NULL, 'Factura',  4);
            INSERT INTO dbo.MovimientoBanco (Fecha, ClaveCuentaBancaria, Tipo, IdConcepto, Importe) VALUES
                ('2025-03-28', 10, 'I', 1, 250),
                ('2025-03-29', 10, 'E', 1, 999),
                ('2025-01-02', 20, 'I', 1,  50);
            """);
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    private static async Task ExecuteAsync(SqlConnection connection, string sql)
    {
#pragma warning disable CA2100 // SQL fijo de pruebas, sin entrada de usuario
        await using var command = new SqlCommand(sql, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class ApiTestGroup : ICollectionFixture<SqlServerFixture>
{
    public const string Name = "Api";
}
