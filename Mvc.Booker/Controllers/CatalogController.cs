using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mvc.Booker.Data;

namespace Mvc.Booker.Controllers;

public class CatalogController(ApplicationDbContext context) : Controller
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

        var service = await context.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (service == null)
        {
            return NotFound();
        }

        return View(service);
    }
}
