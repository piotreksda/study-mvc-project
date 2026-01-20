using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Mvc.Booker.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider, IConfiguration configuration)
    {
        using var scope = serviceProvider.CreateScope();
        var provider = scope.ServiceProvider;

        var context = provider.GetRequiredService<ApplicationDbContext>();
        await context.Database.MigrateAsync();

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = provider.GetRequiredService<UserManager<IdentityUser>>();

        string[] roles = ["Admin", "User"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var adminEmail = configuration["SeedAdmin:Email"];
        var adminPassword = configuration["SeedAdmin:Password"];

        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new IdentityUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(adminUser, adminPassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }
            else if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
        }

        if (!await context.Services.AnyAsync())
        {
            var services = new[]
            {
                new Models.Service { Name = "City Hair Studio", Description = "Haircut and styling package.", Price = 120 },
                new Models.Service { Name = "Conference Room", Description = "Private room rental for up to 10 people.", Price = 220 },
                new Models.Service { Name = "Tennis Court", Description = "Outdoor court with lighting.", Price = 80 }
            };

            context.Services.AddRange(services);
            await context.SaveChangesAsync();

            var baseDate = DateTime.UtcNow.Date.AddDays(1).AddHours(9);
            var slots = services.SelectMany((service, index) => new[]
            {
                new Models.TimeSlot
                {
                    ServiceId = service.Id,
                    Start = baseDate.AddDays(index),
                    End = baseDate.AddDays(index).AddHours(1),
                    IsActive = true
                },
                new Models.TimeSlot
                {
                    ServiceId = service.Id,
                    Start = baseDate.AddDays(index).AddHours(2),
                    End = baseDate.AddDays(index).AddHours(3),
                    IsActive = true
                }
            });

            context.TimeSlots.AddRange(slots);
            await context.SaveChangesAsync();
        }
    }
}
