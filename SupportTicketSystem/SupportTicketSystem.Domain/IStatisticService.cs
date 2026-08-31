using SupportTicketSystem.Domain;

namespace SupportTicketSystem.Application;

public class DashboardStats
{
    public int TotalTickets { get; set; }
    public int OpenTickets { get; set; }
    public int ResolvedTickets { get; set; }
    public int ClosedTickets { get; set; }
    public int BreachedSlaTickets { get; set; }
    public int AvgResolutionHours { get; set; }
}

// ✅ NEW: System-wide stats for Admin
public class SystemReportStats : DashboardStats
{
    public int TotalUsers { get; set; }
    public int TotalAgents { get; set; }
    public int TotalManagers { get; set; }
    public int TotalTeams { get; set; }
    public int TicketsThisWeek { get; set; }
    public int TicketsThisMonth { get; set; }
}

public interface IStatisticService
{
    Task<DashboardStats> GetDashboardAsync(string? userId, UserRole role, int? teamId);
    Task<SystemReportStats> GetSystemReportAsync(); // ✅ ADMIN ONLY
}