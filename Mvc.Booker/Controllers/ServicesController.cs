using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mvc.Booker.Data;
using Mvc.Booker.Models;

namespace Mvc.Booker.Controllers;

[Authorize(Roles = "Admin")]
public class ServicesController(ApplicationDbContext context) : Controller
{
    public async Task<IActionResult> Index()
    {
        var services = await context.Services.AsNoTracking().ToListAsync();
        return View(services);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var service = await context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);
        if (service == null)
        {
            return NotFound();
        }

        return View(service);
    }

    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Service service)
    {
        if (!ModelState.IsValid)
        {
            return View(service);
        }

        context.Services.Add(service);
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var service = await context.Services.FindAsync(id);
        if (service == null)
        {
            return NotFound();
        }

        return View(service);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Service service)
    {
        if (id != service.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(service);
        }

        context.Update(service);
        await context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var service = await context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);
        if (service == null)
        {
            return NotFound();
        }

        return View(service);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var service = await context.Services.FindAsync(id);
        if (service != null)
        {
            context.Services.Remove(service);
            await context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }
}
