using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Mvc.Booker.Data;
using Mvc.Booker.Models;

namespace Mvc.Booker.Tests.Integration;

public static class TestDataHelper
{
    public static async Task<(Service service, TimeSlot slot)> SeedServiceWithSlotAsync(
        CustomWebApplicationFactory factory,
        DateTime start,
        DateTime end)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var service = new Service
        {
            Name = "Test Service",
            Description = "Test description",
            Price = 99
        };

        var slot = new TimeSlot
        {
            Service = service,
            Start = start,
            End = end,
            IsActive = true
        };

        context.Services.Add(service);
        context.TimeSlots.Add(slot);
        await context.SaveChangesAsync();

        return (service, slot);
    }

    public static async Task<IdentityUser> SeedUserAsync(CustomWebApplicationFactory factory, string id, string email, string role)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        var user = new IdentityUser
        {
            Id = id,
            UserName = email,
            Email = email,
            EmailConfirmed = true
        };

        var existing = await userManager.FindByIdAsync(id);
        if (existing == null)
        {
            await userManager.CreateAsync(user, "Pass123!");
            await userManager.AddToRoleAsync(user, role);
            return user;
        }

        if (!await userManager.IsInRoleAsync(existing, role))
        {
            await userManager.AddToRoleAsync(existing, role);
        }

        return existing;
    }

    public static async Task<Reservation> SeedReservationAsync(
        CustomWebApplicationFactory factory,
        string userId,
        int serviceId,
        int slotId,
        ReservationStatus status)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var reservation = new Reservation
        {
            ServiceId = serviceId,
            TimeSlotId = slotId,
            UserId = userId,
            Status = status
        };

        context.Reservations.Add(reservation);
        await context.SaveChangesAsync();

        return reservation;
    }

    public static async Task<Reservation?> FindReservationAsync(CustomWebApplicationFactory factory, int reservationId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Reservations.FindAsync(reservationId);
    }
}
