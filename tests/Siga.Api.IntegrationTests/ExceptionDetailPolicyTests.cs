using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Siga.Api.ErrorHandling;

namespace Siga.Api.IntegrationTests;

/// <summary>
/// SEGURIDAD: el detalle técnico de una excepción nunca debe salir fuera de Development (AGENTS.md §7.1).
/// No usa la colección "Api": no requiere Docker.
/// </summary>
public sealed class ExceptionDetailPolicyTests
{
    private sealed class FakeEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Siga.Api";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("QA")]
    [InlineData("UAT")]
    [InlineData("Testing")]
    [InlineData("Staging")]
    public void CanIncludeDetails_NonDevelopmentEvenWithFlag_ReturnsFalse(string environment) =>
        ExceptionDetailPolicy.CanIncludeDetails(
            new FakeEnvironment(environment), new ErrorHandlingOptions { IncludeExceptionDetails = true })
            .ShouldBeFalse();

    [Fact]
    public void CanIncludeDetails_DevelopmentWithoutFlag_ReturnsFalse() =>
        ExceptionDetailPolicy.CanIncludeDetails(
            new FakeEnvironment(Environments.Development), new ErrorHandlingOptions { IncludeExceptionDetails = false })
            .ShouldBeFalse();

    [Fact]
    public void CanIncludeDetails_DevelopmentWithFlag_ReturnsTrue() =>
        ExceptionDetailPolicy.CanIncludeDetails(
            new FakeEnvironment(Environments.Development), new ErrorHandlingOptions { IncludeExceptionDetails = true })
            .ShouldBeTrue();

    [Fact]
    public void BaseAppSettings_ExceptionDetailsDisabled()
    {
        // appsettings.json es el que aplica en producción: la bandera debe estar apagada.
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
        json.RootElement.GetProperty("ErrorHandling").GetProperty("IncludeExceptionDetails").GetBoolean().ShouldBeFalse();
    }
}
