using System.Net.Http.Json;
using HotelManagementApp.BUS;
using Microsoft.AspNetCore.Mvc.Testing;

namespace IntegrationTests;

public class RoomsApiTests(WebApplicationFactory<Program> app)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task RoomsEndpointReturnsOnlySelectedType()
    {
        using var client = app.CreateClient();
        var rooms = await client.GetFromJsonAsync<Room[]>("/api/rooms?type=A");
        Assert.NotNull(rooms);
        Assert.Contains(rooms, room => room.Number == "101");
        Assert.All(rooms, room => Assert.Equal("A", room.Type));
    }

    [Fact]
    public async Task HealthRespondsInDemoMode()
    {
        using var client = app.CreateClient();
        var response = await client.GetAsync("/api/health");
        response.EnsureSuccessStatusCode();
    }
}
