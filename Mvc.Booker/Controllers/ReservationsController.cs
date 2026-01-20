using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Mvc.Booker.Data;
using Mvc.Booker.Hubs;
using Mvc.Booker.Models;
using Mvc.Booker.ViewModels;

namespace Mvc.Booker.Controllers;

[Authorize]
public class ReservationsController(
    ApplicationDbContext context,
    UserManager<IdentityUser> userManager,
    IEmailSender emailSender,
    IHubContext<ReservationsHub> hubContext) : Controller
{
    public async Task<IActionResult> Index()
    {
        var userId = userManager.GetUserId(User);
        await EnsureUserRoleAsync(userId);

        var reservations = await context.Reservations
            .Include(r => r.Service)
            .Include(r => r.TimeSlot)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        return View(reservations);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var userId = userManager.GetUserId(User);
        var reservation = await context.Reservations
            .Include(r => r.Service)
            .Include(r => r.TimeSlot)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);

        if (reservation == null)
        {
            return NotFound();
        }

        return View(reservation);
    }

    public async Task<IActionResult> Create()
    {
        await PopulateServicesAsync();
        var model = new ReservationCreateViewModel
        {
            TimeSlots = Enumerable.Empty<SelectListItem>()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReservationCreateViewModel model)
    {
        var userId = userManager.GetUserId(User);
        await EnsureUserRoleAsync(userId);

        if (!ModelState.IsValid)
        {
            await PopulateServicesAsync(model.ServiceId, model.TimeSlotId);
            return View(model);
        }

        var slot = await context.TimeSlots
            .Include(ts => ts.Service)
            .FirstOrDefaultAsync(ts => ts.Id == model.TimeSlotId && ts.ServiceId == model.ServiceId && ts.IsActive);
        if (slot == null)
        {
            ModelState.AddModelError(nameof(ReservationCreateViewModel.TimeSlotId), "Selected time slot is not available.");
            await PopulateServicesAsync(model.ServiceId, model.TimeSlotId);
            return View(model);
        }

        var hasReservation = await context.Reservations
            .AnyAsync(r => r.TimeSlotId == slot.Id && r.Status != ReservationStatus.Cancelled);
        if (hasReservation)
        {
            ModelState.AddModelError(nameof(ReservationCreateViewModel.TimeSlotId), "This time slot is already reserved.");
            await PopulateServicesAsync(model.ServiceId, model.TimeSlotId);
            return View(model);
        }

        var reservation = new Reservation
        {
            ServiceId = slot.ServiceId,
            TimeSlotId = slot.Id,
            UserId = userId ?? string.Empty,
            Status = ReservationStatus.Pending
        };

        context.Reservations.Add(reservation);
        await context.SaveChangesAsync();

        await NotifyReservationUpdateAsync(reservation, slot.Service?.Name ?? "Service");
        await SendReservationEmailAsync(userId, "Reservation created", slot);

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var userId = userManager.GetUserId(User);
        var reservation = await context.Reservations
            .Include(r => r.TimeSlot)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);

        if (reservation == null || reservation.Status != ReservationStatus.Pending)
        {
            return NotFound();
        }

        var model = new ReservationEditViewModel
        {
            Id = reservation.Id,
            ServiceId = reservation.ServiceId,
            TimeSlotId = reservation.TimeSlotId
        };

        await PopulateServicesAsync(model.ServiceId, model.TimeSlotId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ReservationEditViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        var userId = userManager.GetUserId(User);
        var reservation = await context.Reservations
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);

        if (reservation == null || reservation.Status != ReservationStatus.Pending)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            await PopulateServicesAsync(model.ServiceId, model.TimeSlotId);
            return View(model);
        }

        var slot = await context.TimeSlots
            .Include(ts => ts.Service)
            .FirstOrDefaultAsync(ts => ts.Id == model.TimeSlotId && ts.ServiceId == model.ServiceId && ts.IsActive);
        if (slot == null)
        {
            ModelState.AddModelError(nameof(ReservationEditViewModel.TimeSlotId), "Selected time slot is not available.");
            await PopulateServicesAsync(model.ServiceId, model.TimeSlotId);
            return View(model);
        }

        var hasReservation = await context.Reservations
            .AnyAsync(r => r.TimeSlotId == slot.Id && r.Status != ReservationStatus.Cancelled && r.Id != reservation.Id);
        if (hasReservation)
        {
            ModelState.AddModelError(nameof(ReservationEditViewModel.TimeSlotId), "This time slot is already reserved.");
            await PopulateServicesAsync(model.ServiceId, model.TimeSlotId);
            return View(model);
        }

        reservation.ServiceId = slot.ServiceId;
        reservation.TimeSlotId = slot.Id;
        await context.SaveChangesAsync();

        await NotifyReservationUpdateAsync(reservation, slot.Service?.Name ?? "Service");
        await SendReservationEmailAsync(userId, "Reservation updated", slot);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = userManager.GetUserId(User);
        var reservation = await context.Reservations
            .Include(r => r.TimeSlot)
            .Include(r => r.Service)
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);

        if (reservation == null)
        {
            return NotFound();
        }

        reservation.Status = ReservationStatus.Cancelled;
        await context.SaveChangesAsync();

        await NotifyReservationUpdateAsync(reservation, reservation.Service?.Name ?? "Service");
        await SendReservationEmailAsync(userId, "Reservation cancelled", reservation.TimeSlot);

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var reservation = await context.Reservations
            .Include(r => r.TimeSlot)
            .Include(r => r.Service)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reservation == null)
        {
            return NotFound();
        }

        reservation.Status = ReservationStatus.Approved;
        await context.SaveChangesAsync();

        await NotifyReservationUpdateAsync(reservation, reservation.Service?.Name ?? "Service");
        await SendReservationEmailAsync(reservation.UserId, "Reservation approved", reservation.TimeSlot);

        return RedirectToAction("Dashboard", "Admin");
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var reservation = await context.Reservations
            .Include(r => r.TimeSlot)
            .Include(r => r.Service)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reservation == null)
        {
            return NotFound();
        }

        reservation.Status = ReservationStatus.Cancelled;
        await context.SaveChangesAsync();

        await NotifyReservationUpdateAsync(reservation, reservation.Service?.Name ?? "Service");
        await SendReservationEmailAsync(reservation.UserId, "Reservation rejected", reservation.TimeSlot);

        return RedirectToAction("Dashboard", "Admin");
    }

    [HttpGet]
    public async Task<IActionResult> AvailableSlots(int serviceId)
    {
        var now = DateTime.UtcNow;
        var slots = await context.TimeSlots
            .Where(ts => ts.ServiceId == serviceId && ts.IsActive && ts.Start >= now)
            .OrderBy(ts => ts.Start)
            .ToListAsync();

        var reservations = await context.Reservations
            .Where(r => r.Status != ReservationStatus.Cancelled)
            .Select(r => r.TimeSlotId)
            .ToListAsync();

        var available = slots
            .Where(ts => !reservations.Contains(ts.Id))
            .Select(ts => new
            {
                ts.Id,
                Start = ts.Start.ToString("yyyy-MM-dd HH:mm"),
                End = ts.End.ToString("yyyy-MM-dd HH:mm")
            });

        return Json(available);
    }

    private async Task PopulateServicesAsync(int? selectedServiceId = null, int? selectedTimeSlotId = null)
    {
        var services = await context.Services.AsNoTracking().ToListAsync();
        ViewBag.Services = new SelectList(services, "Id", "Name", selectedServiceId);

        var slots = new List<SelectListItem>();
        if (selectedServiceId.HasValue)
        {
            slots = await context.TimeSlots
                .Where(ts => ts.ServiceId == selectedServiceId && ts.IsActive)
                .OrderBy(ts => ts.Start)
                .Select(ts => new SelectListItem
                {
                    Value = ts.Id.ToString(),
                    Text = $"{ts.Start:yyyy-MM-dd HH:mm} - {ts.End:HH:mm}",
                    Selected = ts.Id == selectedTimeSlotId
                })
                .ToListAsync();
        }

        ViewBag.TimeSlots = slots;
    }

    private async Task EnsureUserRoleAsync(string? userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return;
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return;
        }

        if (!await userManager.IsInRoleAsync(user, "User") && !await userManager.IsInRoleAsync(user, "Admin"))
        {
            await userManager.AddToRoleAsync(user, "User");
        }
    }

    private async Task NotifyReservationUpdateAsync(Reservation reservation, string serviceName)
    {
        await hubContext.Clients.All.SendAsync("ReservationUpdated", new
        {
            reservation.Id,
            reservation.Status,
            Service = serviceName
        });
    }

    private async Task SendReservationEmailAsync(string? userId, string subject, TimeSlot? slot)
    {
        if (string.IsNullOrWhiteSpace(userId) || slot == null)
        {
            return;
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user?.Email == null)
        {
            return;
        }

        var message = $"Your reservation for {slot.Start:yyyy-MM-dd HH:mm} - {slot.End:HH:mm} has been updated.";
        await emailSender.SendEmailAsync(user.Email, subject, message);
    }
}
