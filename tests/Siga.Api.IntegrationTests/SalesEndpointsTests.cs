using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Siga.Api.IntegrationTests.Infrastructure;

namespace Siga.Api.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class SalesEndpointsTests(SqlServerFixture db) : IDisposable
{
    private readonly SigaApiFactory _factory = new(db.ConnectionString);

    public void Dispose() => _factory.Dispose();

    private async Task<HttpClient> AuthenticatedClientAsync()
    {
        var client = _factory.CreateClient();
        var login = await (await client.LoginAsync(SqlServerFixture.ActiveUser, SqlServerFixture.ActivePassword)).ReadJsonAsync();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", login.GetProperty("data").GetProperty("accessToken").GetString());
        return client;
    }

    private static decimal[] Amounts(JsonElement array) =>
        array.EnumerateArray().Select(e => e.GetDecimal()).ToArray();

    [Fact]
    public async Task GetDashboard_ValidYear_Returns200WithContract()
    {
        var client = await AuthenticatedClientAsync();

        var response = await client.GetAsync($"/api/v1/sales/dashboard?year={SqlServerFixture.SalesYear}");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await response.ReadJsonAsync();
        json.GetProperty("success").GetBoolean().ShouldBeTrue();
        var data = json.GetProperty("data");
        data.GetProperty("year").GetInt32().ShouldBe(SqlServerFixture.SalesYear);
        data.GetProperty("currency").GetString().ShouldBe("MXN");
        data.TryGetProperty("generatedAt", out _).ShouldBeTrue();
        data.GetProperty("availableYears").EnumerateArray().First().GetInt32().ShouldBe(2024);

        var centers = data.GetProperty("costCenters").EnumerateArray().ToList();
        centers.Select(c => c.GetProperty("code").GetString()).ShouldBe(["1", "2"]);

        var arkos = centers[0];
        arkos.GetProperty("name").GetString().ShouldBe("ARKOS");
        var months = Amounts(arkos.GetProperty("months"));
        months.Length.ShouldBe(12);
        months[2].ShouldBe(1500m);                       // factura + remisión, sin la cancelada
        Amounts(arkos.GetProperty("previousMonths"))[2].ShouldBe(800m);

        Amounts(centers[1].GetProperty("months"))[2].ShouldBe(250m);   // ingreso bancario vía CuentasBancarias.CentroCostos

        Amounts(data.GetProperty("unassigned").GetProperty("months"))[0].ShouldBe(150m);
    }

    [Fact]
    public async Task GetDashboard_WithoutToken_Returns401()
    {
        var response = await _factory.CreateClient().GetAsync("/api/v1/sales/dashboard?year=2025");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await response.ReadJsonAsync()).GetProperty("success").GetBoolean().ShouldBeFalse();
    }

    [Theory]
    [InlineData("/api/v1/sales/dashboard?year=1990")]
    [InlineData("/api/v1/sales/dashboard")]
    public async Task GetDashboard_InvalidOrMissingYear_Returns422OutOfRange(string url)
    {
        var client = await AuthenticatedClientAsync();

        var response = await client.GetAsync(url);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var json = await response.ReadJsonAsync();
        var error = json.GetProperty("errors").EnumerateArray().Single();
        error.GetProperty("field").GetString().ShouldBe("year");
        error.GetProperty("code").GetString().ShouldBe("OUT_OF_RANGE");
    }
}
