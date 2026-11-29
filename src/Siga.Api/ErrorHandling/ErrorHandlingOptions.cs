namespace Siga.Api.ErrorHandling;

public sealed class ErrorHandlingOptions
{
    public const string SectionName = "ErrorHandling";

    /// <summary>
    /// Incluye el detalle técnico de la excepción en la respuesta. Solo tiene efecto si además el ambiente es
    /// Development (ver <see cref="ExceptionDetailPolicy"/>). Solo debe estar en true en appsettings.Development.json.
    /// </summary>
    public bool IncludeExceptionDetails { get; init; }
}
