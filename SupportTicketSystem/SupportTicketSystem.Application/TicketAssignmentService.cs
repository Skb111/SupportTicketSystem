namespace SupportTicketSystem.Application;

using SupportTicketSystem.Domain;
using SupportTicketSystem.Infrastructure;

public interface ITicketAssignmentService  
{
    Task<(bool Ok, string Error)> AssignToTeamAsync(int ticketId, int teamId, int managerTeamId);
    Task<(bool Ok, string Error)> AssignToAgentAsync(int ticketId, string agentId, int managerTeamId);
}

public class TicketAssignmentService : ITicketAssignmentService
{
    private readonly IAppDbContext _db;  // ← NOW FOUND because of the using above

    public TicketAssignmentService(IAppDbContext db) => _db = db;

    public async Task<(bool Ok, string Error)> AssignToTeamAsync(int ticketId, int targetTeamId, int managerTeamId)
    {
        if (targetTeamId != managerTeamId) return (false, "You can only assign to your own team");
        var ticket = await _db.Tickets.FindAsync(ticketId);
        if (ticket == null) return (false, "Ticket not found");

        ticket.AssignedTeamId = targetTeamId;
        ticket.AssignedAgentId = null;
        ticket.Status = TicketStatus.Assigned;
        ticket.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (true, "Ticket assigned to team");
    }

    public async Task<(bool Ok, string Error)> AssignToAgentAsync(int ticketId, string agentId, int managerTeamId)
    {
        var agent = await _db.Users.FindAsync(agentId);
        if (agent == null || agent.TeamId != managerTeamId) return (false, "Agent not in your team");

        var ticket = await _db.Tickets.FindAsync(ticketId);
        if (ticket == null) return (false, "Ticket not found");

        ticket.AssignedTeamId = managerTeamId;
        ticket.AssignedAgentId = agentId;
        ticket.Status = TicketStatus.Assigned;
        ticket.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (true, "Ticket assigned to agent");
    }
}