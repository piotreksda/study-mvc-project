using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Mvc.Booker.Models;
using Xunit;

namespace Mvc.Booker.Tests.Integration;

public class ReservationFlowTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task Available_slots_excludes_past_and_reserved()
    {
        var userId = Guid.NewGuid().ToString();
        await TestDataHelper.SeedUserAsync(factory, userId, "user@local", "User");

        var pastStart = DateTime.UtcNow.AddHours(-5);
        var pastEnd = DateTime.UtcNow.AddHours(-4);
        var futureStart = DateTime.UtcNow.AddHours(4);
        var futureEnd = DateTime.UtcNow.AddHours(5);

        var (service, pastSlot) = await TestDataHelper.SeedServiceWithSlotAsync(factory, pastStart, pastEnd);
        var (_, futureSlot) = await TestDataHelper.SeedServiceWithSlotAsync(factory, futureStart, futureEnd);

        await TestDataHelper.SeedReservationAsync(factory, userId, service.Id, futureSlot.Id, ReservationStatus.Approved);

        using var client = CreateClientWithUser(userId, "user@local", "User");
        var response = await client.GetAsync($"/Reservations/AvailableSlots?serviceId={service.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadAsStringAsync();
        var slots = JsonSerializer.Deserialize<List<AvailableSlotDto>>(payload, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? new List<AvailableSlotDto>();

        Assert.DoesNotContain(slots, slot => slot.Id == pastSlot.Id);
        Assert.DoesNotContain(slots, slot => slot.Id == futureSlot.Id);
    }

    [Fact]
    public async Task Create_reservation_sets_pending()
    {
        var userId = Guid.NewGuid().ToString();
        await TestDataHelper.SeedUserAsync(factory, userId, "user2@local", "User");

        var start = DateTime.UtcNow.AddHours(3);
        var end = start.AddHours(1);
        var (service, slot) = await TestDataHelper.SeedServiceWithSlotAsync(factory, start, end);

        using var client = CreateClientWithUser(userId, "user2@local", "User");
        var token = await TestHttpHelper.GetAntiforgeryTokenAsync(client, "/Reservations/Create");
        var response = await client.PostAsync("/Reservations/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["ServiceId"] = service.Id.ToString(),
            ["TimeSlotId"] = slot.Id.ToString(),
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<Data.ApplicationDbContext>();
        var reservation = context.Reservations.Single(r => r.UserId == userId && r.TimeSlotId == slot.Id);
        Assert.Equal(ReservationStatus.Pending, reservation.Status);
    }

    [Fact]
    public async Task Create_reservation_blocks_double_booking()
    {
        var userId = Guid.NewGuid().ToString();
        await TestDataHelper.SeedUserAsync(factory, userId, "user3@local", "User");

        var start = DateTime.UtcNow.AddHours(6);
        var end = start.AddHours(1);
        var (service, slot) = await TestDataHelper.SeedServiceWithSlotAsync(factory, start, end);

        await TestDataHelper.SeedReservationAsync(factory, userId, service.Id, slot.Id, ReservationStatus.Approved);

        using var client = CreateClientWithUser(userId, "user3@local", "User");
        var token = await TestHttpHelper.GetAntiforgeryTokenAsync(client, "/Reservations/Create");
        var response = await client.PostAsync("/Reservations/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["ServiceId"] = service.Id.ToString(),
            ["TimeSlotId"] = slot.Id.ToString(),
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("already reserved", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Cancel_reservation_sets_cancelled()
    {
        var userId = Guid.NewGuid().ToString();
        await TestDataHelper.SeedUserAsync(factory, userId, "user4@local", "User");

        var start = DateTime.UtcNow.AddHours(8);
        var end = start.AddHours(1);
        var (service, slot) = await TestDataHelper.SeedServiceWithSlotAsync(factory, start, end);
        var reservation = await TestDataHelper.SeedReservationAsync(factory, userId, service.Id, slot.Id, ReservationStatus.Pending);

        using var client = CreateClientWithUser(userId, "user4@local", "User");
        var token = await TestHttpHelper.GetAntiforgeryTokenAsync(client, "/Reservations");
        var response = await client.PostAsync($"/Reservations/Cancel/{reservation.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var updated = await TestDataHelper.FindReservationAsync(factory, reservation.Id);
        Assert.NotNull(updated);
        Assert.Equal(ReservationStatus.Cancelled, updated!.Status);
    }

    [Fact]
    public async Task Edit_not_allowed_when_not_pending()
    {
        var userId = Guid.NewGuid().ToString();
        await TestDataHelper.SeedUserAsync(factory, userId, "user5@local", "User");

        var start = DateTime.UtcNow.AddHours(10);
        var end = start.AddHours(1);
        var (service, slot) = await TestDataHelper.SeedServiceWithSlotAsync(factory, start, end);
        var reservation = await TestDataHelper.SeedReservationAsync(factory, userId, service.Id, slot.Id, ReservationStatus.Approved);

        using var client = CreateClientWithUser(userId, "user5@local", "User");
        var response = await client.GetAsync($"/Reservations/Edit/{reservation.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private HttpClient CreateClientWithUser(string userId, string email, string role)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        client.DefaultRequestHeaders.Add("X-UserId", userId);
        client.DefaultRequestHeaders.Add("X-UserEmail", email);
        client.DefaultRequestHeaders.Add("X-UserRole", role);
        return client;
    }

    private sealed class AvailableSlotDto
    {
        public int Id { get; set; }
        public string? Start { get; set; }
        public string? End { get; set; }
    }
}
