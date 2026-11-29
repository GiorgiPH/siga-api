using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Siga.Api.IntegrationTests.Infrastructure;

namespace Siga.Api.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class IncomeEndpointsTests(SqlServerFixture db) : IDisposable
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

        var response = await client.GetAsync($"/api/v1/income/dashboard?year={SqlServerFixture.SalesYear}");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await response.ReadJsonAsync();
        json.GetProperty("success").GetBoolean().ShouldBeTrue();
        var data = json.GetProperty("data");
        data.GetProperty("year").GetInt32().ShouldBe(SqlServerFixture.SalesYear);
        data.GetProperty("currency").GetString().ShouldBe("MXN");
        data.GetProperty("availableYears").EnumerateArray().First().GetInt32().ShouldBe(2024);

        var arkos = data.GetProperty("costCenters").EnumerateArray().Single();
        arkos.GetProperty("name").GetString().ShouldBe("ARKOS");
        var months = Amounts(arkos.GetProperty("months"));
        months[2].ShouldBe(600m);                                       // pago de factura; el cobro en cero no cuenta
        months[3].ShouldBe(400m);                                       // pago de remisión
        Amounts(arkos.GetProperty("previousMonths"))[2].ShouldBe(800m);
        Amounts(data.GetProperty("unassigned").GetProperty("months"))[0].ShouldBe(100m);  // factura sin centro

        var accounts = data.GetProperty("bankAccounts").EnumerateArray().ToList();
        accounts[0].GetProperty("code").GetString().ShouldBe("10");
        accounts[0].GetProperty("detail").GetString().ShouldBe("****4567");
        accounts[0].GetProperty("amount").GetDecimal().ShouldBe(700m);
        accounts[0].GetProperty("previousAmount").GetDecimal().ShouldBe(800m);
        accounts[1].GetProperty("amount").GetDecimal().ShouldBe(400m);

        data.GetProperty("paymentMethods").EnumerateArray().First().GetProperty("name").GetString().ShouldBe("Efectivo");

        var summary = data.GetProperty("summary");
        summary.GetProperty("collectionCount").GetInt32().ShouldBe(3);
        summary.GetProperty("surcharges").GetDecimal().ShouldBe(10m);
        summary.GetProperty("billedTotal").GetDecimal().ShouldBe(1600m);
        summary.GetProperty("receivableBalance").GetDecimal().ShouldBe(500m);
        summary.GetProperty("receivableDocuments").GetInt32().ShouldBe(2);

        // La cuenta completa nunca viaja al cliente.
        (await response.Content.ReadAsStringAsync()).ShouldNotContain("012345678901234567");
    }

    [Fact]
    public async Task GetDashboard_WithoutToken_Returns401()
    {
        var response = await _factory.CreateClient().GetAsync("/api/v1/income/dashboard?year=2025");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await response.ReadJsonAsync()).GetProperty("success").GetBoolean().ShouldBeFalse();
    }

    [Theory]
    [InlineData("/api/v1/income/dashboard?year=1990")]
    [InlineData("/api/v1/income/dashboard")]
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
