namespace Siga.Api.ErrorHandling;

/// <summary>
/// SEGURIDAD: decide si una respuesta de error puede llevar detalle técnico. Doble candado: ambiente Development
/// Y bandera explícita. En cualquier otro ambiente (Production, QA, Testing, o sin ASPNETCORE_ENVIRONMENT,
/// que .NET trata como Production) el detalle NUNCA se envía, aunque la bandera esté activa por error.
/// </summary>
public static class ExceptionDetailPolicy
{
    public static bool CanIncludeDetails(IHostEnvironment environment, ErrorHandlingOptions options)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(options);
        return environment.IsDevelopment() && options.IncludeExceptionDetails;
    }
}
