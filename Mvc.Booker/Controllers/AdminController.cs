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
}
