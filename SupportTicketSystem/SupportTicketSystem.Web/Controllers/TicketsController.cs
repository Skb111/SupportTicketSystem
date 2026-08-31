using SupportTicketSystem.Application;
using SupportTicketSystem.Domain;
using Microsoft.AspNetCore.Mvc;

namespace SupportTicketSystem.Web.Controllers;

public class TicketsController : Controller
{
    private readonly ITicketService _ticketService;
    private readonly IStatisticService _statsService;

    public TicketsController(ITicketService ticketService, IStatisticService statsService)
    {
        _ticketService = ticketService;
        _statsService = statsService;
    }

    private string CurrentUserId => HttpContext.Session.GetString("UserId") ?? "";
    private UserRole CurrentRole => Enum.Parse<UserRole>(HttpContext.Session.GetString("UserRole") ?? nameof(UserRole.Customer));
    private int? CurrentTeamId => HttpContext.Session.GetInt32("UserTeamId");
    private bool IsLoggedIn => !string.IsNullOrEmpty(CurrentUserId);

    private IActionResult EnsureAuth() => IsLoggedIn ? null! : RedirectToAction("Login", "Auth");

    public async Task<IActionResult> Index(
    TicketFilter filter,
    string? Search, string? Status, string? Priority,
    string? DateFrom, string? DateTo)
    {
        var auth = EnsureAuth(); if (auth != null) return auth;

        // ✅ Map query string values to filter object
        if (!string.IsNullOrEmpty(Status)) filter.Status = Enum.Parse<TicketStatus>(Status);
        if (!string.IsNullOrEmpty(Priority)) filter.Priority = Enum.Parse<TicketPriority>(Priority);
        if (!string.IsNullOrEmpty(DateFrom)) filter.DateFrom = DateTime.Parse(DateFrom);
        if (!string.IsNullOrEmpty(DateTo)) filter.DateTo = DateTime.Parse(DateTo).AddDays(1);

        var (items, total) = await _ticketService.GetFilteredAsync(filter, CurrentUserId, CurrentRole, CurrentTeamId);

        // ✅ Optional: Search by Subject (manual filter)
        if (!string.IsNullOrWhiteSpace(Search))
            items = items.Where(t => t.Subject.Contains(Search, StringComparison.OrdinalIgnoreCase)).ToList();

        ViewBag.Stats = await _statsService.GetDashboardAsync(CurrentUserId, CurrentRole, CurrentTeamId);
        ViewBag.TotalPages = (int)Math.Ceiling(total / (double)filter.PageSize);
        ViewBag.UserName = HttpContext.Session.GetString("UserName");
        ViewBag.UserRole = CurrentRole; ViewBag.TeamId = CurrentTeamId;
        return View(items);
    }

    [HttpGet] public IActionResult Create() { var a = EnsureAuth(); if (a != null) return a; return View(); }
    [HttpPost]
    public async Task<IActionResult> Create(TicketCreateDto dto)
    {
        var a = EnsureAuth(); if (a != null) return a;
        var r = await _ticketService.CreateAsync(dto, CurrentUserId);
        TempData["Message"] = r.Success ? $"✅ {r.Message}" : $"❌ {r.Message}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Reopen(int id)
    {
        var a = EnsureAuth(); if (a != null) return a;
        var r = await _ticketService.ReopenAsync(id, CurrentUserId);
        TempData["Message"] = r.Success ? $"✅ {r.Message}" : $"❌ {r.Message}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Close(int id)
    {
        var a = EnsureAuth(); if (a != null) return a;
        var r = await _ticketService.CloseAsync(id, CurrentUserId, CurrentRole);
        TempData["Message"] = r.Success ? $"✅ {r.Message}" : $"❌ {r.Message}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> UpdateStatus(int id, TicketStatus newStatus)
    {
        var a = EnsureAuth(); if (a != null) return a;
        var r = await _ticketService.UpdateStatusAsync(id, newStatus, CurrentUserId, CurrentRole, CurrentTeamId);
        TempData["Message"] = r.Success ? $"✅ {r.Message}" : $"❌ {r.Message}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> UpdatePriority(int id, TicketPriority newPriority)
    {
        var a = EnsureAuth(); if (a != null) return a;
        var r = await _ticketService.UpdatePriorityAsync(id, newPriority, CurrentUserId, CurrentRole, CurrentTeamId);
        TempData["Message"] = r.Success ? $"✅ {r.Message}" : $"❌ {r.Message}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> AssignToSelf(int id)
    {
        var a = EnsureAuth(); if (a != null) return a;
        if (CurrentRole != UserRole.SupportAgent || !CurrentTeamId.HasValue)
        { TempData["Message"] = "❌ Only agents can assign to themselves"; return RedirectToAction(nameof(Index)); }
        var r = await _ticketService.AssignToSelfAsync(id, CurrentUserId, CurrentTeamId.Value);
        TempData["Message"] = r.Success ? $"✅ {r.Message}" : $"❌ {r.Message}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Resolve(int id)
    {
        var a = EnsureAuth(); if (a != null) return a;
        var r = await _ticketService.ResolveAsync(id, CurrentUserId, CurrentRole, CurrentTeamId);
        TempData["Message"] = r.Success ? $"✅ {r.Message}" : $"❌ {r.Message}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Assign(TicketAssignDto dto)
    {
        var a = EnsureAuth(); if (a != null) return a;
        var r = await _ticketService.AssignAsync(dto, CurrentTeamId ?? 0, CurrentRole);
        TempData["Message"] = r.Success ? $"✅ {r.Message}" : $"❌ {r.Message}";
        return RedirectToAction(nameof(Index));
    }
}