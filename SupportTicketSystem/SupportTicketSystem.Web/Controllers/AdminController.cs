using SupportTicketSystem.Application;
using SupportTicketSystem.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace SupportTicketSystem.Web.Controllers;

public class AdminController : Controller
{
    private readonly IAppDbContext _db;
    private readonly IStatisticService _stats;

    public AdminController(IAppDbContext db, IStatisticService stats)
    {
        _db = db;
        _stats = stats;
    }

    private bool IsAdmin => HttpContext.Session.GetString("UserRole") == nameof(UserRole.Administrator);
    private IActionResult NoAccess() => IsAdmin ? null! : RedirectToAction("Index", "Tickets");

    public async Task<IActionResult> Dashboard()
    {
        if (NoAccess() != null) return NoAccess()!;
        ViewBag.Report = await _stats.GetSystemReportAsync();
        return View();
    }

    public async Task<IActionResult> Users()
    {
        if (NoAccess() != null) return NoAccess()!;
        return View(await _db.Users.OrderBy(u => u.FullName).ToListAsync());
    }

    public async Task<IActionResult> Teams()
    {
        if (NoAccess() != null) return NoAccess()!;
        return View(await _db.Teams.ToListAsync());
    }

    public async Task<IActionResult> Categories()
    {
        if (NoAccess() != null) return NoAccess()!;
        return View(await _db.Categories.ToListAsync());
    }

    public async Task<IActionResult> AllTickets()
    {
        if (NoAccess() != null) return NoAccess()!;
        // return View(await _db.Tickets.Include(t => t.Category).OrderByDescending(t => t.CreatedAt).ToListAsync());

        // ✅ NEW:
        return View(await _db.Tickets.OrderByDescending(t => t.CreatedAt).ToListAsync());
    }
}