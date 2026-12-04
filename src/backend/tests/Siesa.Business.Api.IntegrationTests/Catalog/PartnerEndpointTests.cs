using System.Net;
using System.Net.Http.Json;
using Siesa.Business.Application.Modules.Catalog.Partners;

namespace Siesa.Business.Api.IntegrationTests.Catalog;

/// <summary>Suppliers and customers expose the same routes, so every test runs against both (HU-02).</summary>
[Collection(ApiCollection.Name)]
public sealed class PartnerEndpointTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    public static TheoryData<string> Routes() => new("/api/suppliers", "/api/customers");

    private async Task<PartnerDto> CreateAsync(string route, string name)
    {
        var response = await _client.PostAsJsonAsync(route, new { name, taxId = "900123", email = "contact@example.com", phone = "3001234567" });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PartnerDto>())!;
    }

    private static string Unique(string prefix) => $"{prefix} {Guid.NewGuid():N}"[..24];

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Post_CreatesAnActivePartner(string route)
    {
        var response = await _client.PostAsJsonAsync(route, new { name = "  New partner  ", taxId = (string?)null, email = "", phone = (string?)null });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var partner = await response.Content.ReadFromJsonAsync<PartnerDto>();
        Assert.Equal("New partner", partner!.Name);
        Assert.Null(partner.Email);
        Assert.True(partner.IsActive);
        Assert.Equal($"{route}/{partner.Id}", response.Headers.Location!.ToString());
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Post_Returns400_WhenTheNameIsBlank(string route)
    {
        var response = await _client.PostAsJsonAsync(route, new { name = "   ", email = "bad" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"Name\":[\"Name is required.\"]", body);
        Assert.Contains("Email is not valid.", body);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task GetList_FiltersBySearchAndStatus(string route)
    {
        var name = Unique("Search");
        var partner = await CreateAsync(route, name);

        var found = await _client.GetFromJsonAsync<List<PartnerDto>>($"{route}?search={Uri.EscapeDataString(name)}&isActive=true");
        var none = await _client.GetFromJsonAsync<List<PartnerDto>>($"{route}?search={Uri.EscapeDataString(name)}&isActive=false");

        Assert.Equal(partner.Id, Assert.Single(found!).Id);
        Assert.Empty(none!);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task GetById_ReturnsThePartner_Or404(string route)
    {
        var partner = await CreateAsync(route, Unique("ById"));

        var found = await _client.GetFromJsonAsync<PartnerDto>($"{route}/{partner.Id}");
        var missing = await _client.GetAsync(new Uri($"{route}/999999999", UriKind.Relative));

        Assert.Equal(partner.Name, found!.Name);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Put_UpdatesThePartner_Or404_Or400(string route)
    {
        var partner = await CreateAsync(route, Unique("Put"));

        var response = await _client.PutAsJsonAsync($"{route}/{partner.Id}", new { name = "Renamed", taxId = "1", email = (string?)null, phone = "2" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<PartnerDto>();
        Assert.Equal("Renamed", updated!.Name);
        Assert.Null(updated.Email);

        var missing = await _client.PutAsJsonAsync($"{route}/999999999", new { name = "X" });
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        var invalid = await _client.PutAsJsonAsync($"{route}/{partner.Id}", new { name = "" });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task PatchStatus_DeactivatesThePartner_Or404(string route)
    {
        var partner = await CreateAsync(route, Unique("Status"));

        var response = await _client.PatchAsJsonAsync($"{route}/{partner.Id}/status", new { isActive = false });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False((await _client.GetFromJsonAsync<PartnerDto>($"{route}/{partner.Id}"))!.IsActive);
        var missing = await _client.PatchAsJsonAsync($"{route}/999999999/status", new { isActive = false });
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }
}
