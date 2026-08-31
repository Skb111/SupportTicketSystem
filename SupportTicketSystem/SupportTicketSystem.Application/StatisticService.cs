using SupportTicketSystem.Domain;
using Microsoft.EntityFrameworkCore;

namespace SupportTicketSystem.Application;

public class StatisticService : IStatisticService
{
    private readonly IAppDbContext _db;
    public StatisticService(IAppDbContext db) => _db = db;

    public async Task<DashboardStats> GetDashboardAsync(string? userId, UserRole role, int? teamId)
    {
        IQueryable<Ticket> q = role switch
        {
            UserRole.Customer => _db.Tickets.Where(t => t.CustomerId == userId),
            UserRole.SupportAgent => _db.Tickets.Where(t => t.AssignedAgentId == userId || t.AssignedTeamId == teamId),
            UserRole.SupportManager => _db.Tickets.Where(t => t.AssignedTeamId == teamId),
            _ => _db.Tickets
        };

        // ✅ FETCH FIRST → COUNT IN MEMORY (IsSlaBreached is C# logic, cannot go to SQL)
        var list = await q.ToListAsync();

        return new DashboardStats
        {
            TotalTickets = list.Count,
            OpenTickets = list.Count(t =>
                t.Status == TicketStatus.Open ||
                t.Status == TicketStatus.Assigned ||
                t.Status == TicketStatus.InProgress),
            ResolvedTickets = list.Count(t => t.Status == TicketStatus.Resolved),
            ClosedTickets = list.Count(t => t.Status == TicketStatus.Closed),
            BreachedSlaTickets = list.Count(t => t.IsSlaBreached) // ✅ COUNT IN MEMORY, NOT IN SQL
        };
    }

    public async Task<SystemReportStats> GetSystemReportAsync()
    {
        var weekAgo = DateTime.UtcNow.AddDays(-7);
        var monthAgo = DateTime.UtcNow.AddDays(-30);
        var users = await _db.Users.ToListAsync();

        // ✅ FETCH FIRST → COUNT IN MEMORY
        var allTickets = await _db.Tickets.ToListAsync();

        return new SystemReportStats
        {
            TotalTickets = allTickets.Count,
            OpenTickets = allTickets.Count(t =>
                t.Status == TicketStatus.Open ||
                t.Status == TicketStatus.Assigned ||
                t.Status == TicketStatus.InProgress),
            ResolvedTickets = allTickets.Count(t => t.Status == TicketStatus.Resolved),
            ClosedTickets = allTickets.Count(t => t.Status == TicketStatus.Closed),
            BreachedSlaTickets = allTickets.Count(t => t.IsSlaBreached), // ✅ SAFE NOW
            TotalUsers = users.Count,
            TotalAgents = users.Count(u => u.Role == UserRole.SupportAgent),
            TotalManagers = users.Count(u => u.Role == UserRole.SupportManager),
            TotalTeams = await _db.Teams.CountAsync(),
            TicketsThisWeek = allTickets.Count(t => t.CreatedAt >= weekAgo),
            TicketsThisMonth = allTickets.Count(t => t.CreatedAt >= monthAgo)
        };
    }
}