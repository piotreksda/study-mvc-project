using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Mvc.Booker.Data;
using Mvc.Booker.Models;

namespace Mvc.Booker.Controllers;

[Authorize(Roles = "Admin")]
public class TimeSlotsController(ApplicationDbContext context) : Controller
{
    public async Task<IActionResult> Index(int? serviceId)
    {
        var query = context.TimeSlots
            .Include(ts => ts.Service)
            .AsNoTracking();

        if (serviceId.HasValue)
        {
            query = query.Where(ts => ts.ServiceId == serviceId);
        }

        ViewBag.ServiceId = serviceId;
        return View(await query.OrderBy(ts => ts.Start).ToListAsync());
    }

    public async Task<IActionResult> Create()
    {
        await PopulateServicesAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TimeSlot timeSlot)
    {
        if (timeSlot.End <= timeSlot.Start)
        {
            ModelState.AddModelError(nameof(TimeSlot.End), "End time must be after start time.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateServicesAsync();
            return View(timeSlot);
        }

        context.TimeSlots.Add(timeSlot);
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var timeSlot = await context.TimeSlots.FindAsync(id);
        if (timeSlot == null)
        {
            return NotFound();
        }

        await PopulateServicesAsync();
        return View(timeSlot);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TimeSlot timeSlot)
    {
        if (id != timeSlot.Id)
        {
            return NotFound();
        }

        if (timeSlot.End <= timeSlot.Start)
        {
            ModelState.AddModelError(nameof(TimeSlot.End), "End time must be after start time.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateServicesAsync();
            return View(timeSlot);
        }

        context.Update(timeSlot);
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var timeSlot = await context.TimeSlots
            .Include(ts => ts.Service)
            .AsNoTracking()
            .FirstOrDefaultAsync(ts => ts.Id == id);
        if (timeSlot == null)
        {
            return NotFound();
        }

        return View(timeSlot);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var timeSlot = await context.TimeSlots.FindAsync(id);
        if (timeSlot != null)
        {
            context.TimeSlots.Remove(timeSlot);
            await context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateServicesAsync()
    {
        var services = await context.Services.AsNoTracking().ToListAsync();
        ViewBag.ServiceId = new SelectList(services, "Id", "Name");
    }
}
