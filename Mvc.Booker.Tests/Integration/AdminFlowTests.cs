using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Mvc.Booker.Models;
using Xunit;

namespace Mvc.Booker.Tests.Integration;

public class AdminFlowTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task Admin_dashboard_accessible_for_admin()
    {
        var adminId = Guid.NewGuid().ToString();
        await TestDataHelper.SeedUserAsync(factory, adminId, "admin@local", "Admin");

        using var client = CreateClientWithUser(adminId, "admin@local", "Admin");
        var response = await client.GetAsync("/Admin/Dashboard");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Approve_sets_status_to_approved()
    {
        var adminId = Guid.NewGuid().ToString();
        await TestDataHelper.SeedUserAsync(factory, adminId, "admin2@local", "Admin");

        var userId = Guid.NewGuid().ToString();
        await TestDataHelper.SeedUserAsync(factory, userId, "user@local", "User");

        var start = DateTime.UtcNow.AddHours(4);
        var end = start.AddHours(1);
        var (service, slot) = await TestDataHelper.SeedServiceWithSlotAsync(factory, start, end);
        var reservation = await TestDataHelper.SeedReservationAsync(factory, userId, service.Id, slot.Id, ReservationStatus.Pending);

        using var client = CreateClientWithUser(adminId, "admin2@local", "Admin");
        var token = await TestHttpHelper.GetAntiforgeryTokenAsync(client, "/Admin/Dashboard");
        var response = await client.PostAsync($"/Reservations/Approve/{reservation.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var updated = await TestDataHelper.FindReservationAsync(factory, reservation.Id);
        Assert.NotNull(updated);
        Assert.Equal(ReservationStatus.Approved, updated!.Status);
    }

    [Fact]
    public async Task Reject_sets_status_to_cancelled()
    {
        var adminId = Guid.NewGuid().ToString();
        await TestDataHelper.SeedUserAsync(factory, adminId, "admin3@local", "Admin");

        var userId = Guid.NewGuid().ToString();
        await TestDataHelper.SeedUserAsync(factory, userId, "user2@local", "User");

        var start = DateTime.UtcNow.AddHours(6);
        var end = start.AddHours(1);
        var (service, slot) = await TestDataHelper.SeedServiceWithSlotAsync(factory, start, end);
        var reservation = await TestDataHelper.SeedReservationAsync(factory, userId, service.Id, slot.Id, ReservationStatus.Pending);

        using var client = CreateClientWithUser(adminId, "admin3@local", "Admin");
        var token = await TestHttpHelper.GetAntiforgeryTokenAsync(client, "/Admin/Dashboard");
        var response = await client.PostAsync($"/Reservations/Reject/{reservation.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var updated = await TestDataHelper.FindReservationAsync(factory, reservation.Id);
        Assert.NotNull(updated);
        Assert.Equal(ReservationStatus.Cancelled, updated!.Status);
    }

    [Fact]
    public async Task Calendar_shows_statuses()
    {
        var adminId = Guid.NewGuid().ToString();
        await TestDataHelper.SeedUserAsync(factory, adminId, "admin4@local", "Admin");

        var userId = Guid.NewGuid().ToString();
        await TestDataHelper.SeedUserAsync(factory, userId, "user3@local", "User");

        var start = DateTime.UtcNow.AddDays(1).Date.AddHours(9);
        var (serviceApproved, slotApproved) = await TestDataHelper.SeedServiceWithSlotAsync(factory, start, start.AddHours(1));
        var (servicePending, slotPending) = await TestDataHelper.SeedServiceWithSlotAsync(factory, start.AddHours(2), start.AddHours(3));
        _ = await TestDataHelper.SeedServiceWithSlotAsync(factory, start.AddHours(4), start.AddHours(5));

        await TestDataHelper.SeedReservationAsync(factory, userId, serviceApproved.Id, slotApproved.Id, ReservationStatus.Approved);
        await TestDataHelper.SeedReservationAsync(factory, userId, servicePending.Id, slotPending.Id, ReservationStatus.Pending);

        using var client = CreateClientWithUser(adminId, "admin4@local", "Admin");
        var response = await client.GetAsync("/Admin/Calendar");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Approved", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Pending", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Free", body, StringComparison.OrdinalIgnoreCase);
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
}
