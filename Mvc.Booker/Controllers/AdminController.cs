using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mvc.Booker.Data;
using Mvc.Booker.Models;
using Mvc.Booker.ViewModels;

namespace Mvc.Booker.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(ApplicationDbContext context) : Controller
{
    public async Task<IActionResult> Dashboard()
    {
        var now = DateTime.UtcNow;
        var pending = await context.Reservations
            .Include(r => r.Service)
            .Include(r => r.TimeSlot)
            .Include(r => r.User)
            .Where(r => r.Status == ReservationStatus.Pending)
            .OrderBy(r => r.TimeSlot!.Start)
            .AsNoTracking()
            .ToListAsync();

        var viewModel = new AdminDashboardViewModel
        {
            TotalReservations = await context.Reservations.CountAsync(),
            PendingReservations = pending.Count,
            ApprovedReservations = await context.Reservations.CountAsync(r => r.Status == ReservationStatus.Approved),
            UpcomingSlots = await context.TimeSlots.CountAsync(ts => ts.Start >= now && ts.IsActive),
            PendingList = pending
        };

        return View(viewModel);
    }

    public async Task<IActionResult> Calendar()
    {
        var startDate = DateTime.UtcNow.Date;
        var endDate = startDate.AddDays(14);

        var reservations = await context.Reservations
            .Include(r => r.Service)
            .Include(r => r.TimeSlot)
            .Include(r => r.User)
            .Where(r => r.TimeSlot != null && r.TimeSlot.Start >= startDate && r.TimeSlot.Start < endDate)
            .OrderBy(r => r.TimeSlot!.Start)
            .AsNoTracking()
            .ToListAsync();

        var entriesByDay = reservations
            .GroupBy(r => r.TimeSlot!.Start.Date)
            .ToDictionary(
                g => g.Key,
                g => g.Select(r => new ViewModels.AdminCalendarEntry
                {
                    ServiceName = r.Service?.Name ?? "Service",
                    Start = r.TimeSlot!.Start,
                    End = r.TimeSlot!.End,
                    Status = r.Status,
                    UserDisplay = r.User?.Email ?? r.UserId
                }).ToList());

        var days = new List<ViewModels.AdminCalendarDay>();
        for (var date = startDate; date < endDate; date = date.AddDays(1))
        {
            entriesByDay.TryGetValue(date, out var entries);
            days.Add(new ViewModels.AdminCalendarDay
            {
                Date = date,
                Entries = entries ?? new List<ViewModels.AdminCalendarEntry>()
            });
        }

        var viewModel = new ViewModels.AdminCalendarViewModel
        {
            Days = days
        };

        return View(viewModel);
    }
}
