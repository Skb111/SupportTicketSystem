using SupportTicketSystem.Domain;
using Microsoft.EntityFrameworkCore;

namespace SupportTicketSystem.Application;

public class TicketService : ITicketService
{
    private readonly IAppDbContext _db;

    public TicketService(IAppDbContext db) => _db = db;

    // Allowed status transitions
    private static readonly Dictionary<TicketStatus, TicketStatus[]> AllowedTransitions = new()
    {
        [TicketStatus.Open] = new[] { TicketStatus.Assigned, TicketStatus.InProgress, TicketStatus.Cancelled },
        [TicketStatus.Assigned] = new[] { TicketStatus.InProgress, TicketStatus.Cancelled },
        [TicketStatus.InProgress] = new[] { TicketStatus.Resolved, TicketStatus.Cancelled },
        [TicketStatus.Resolved] = new[] { TicketStatus.Closed, TicketStatus.Reopened },
        [TicketStatus.Reopened] = new[] { TicketStatus.InProgress, TicketStatus.Cancelled },
        [TicketStatus.Closed] = Array.Empty<TicketStatus>(),
        [TicketStatus.Cancelled] = Array.Empty<TicketStatus>()
    };

    // Row-Level Security Filter
    // Row-Level Security Filter
    private IQueryable<Ticket> ApplySecurity(IQueryable<Ticket> q, string? userId, UserRole role, int? teamId)
        => role switch
        {
            UserRole.Customer => q.Where(t => t.CustomerId == userId),
            //  AGENT: Show tickets assigned to THEM + their TEAM + UNASSIGNED tickets in THEIR category
            UserRole.SupportAgent => q.Where(t =>
                t.AssignedAgentId == userId ||
                t.AssignedTeamId == teamId ||
                (t.AssignedTeamId == null && t.CategoryId == 1)), // Category 1 = Technical
                                                                  //  MANAGER: Show ALL tickets in their team + UNASSIGNED
            UserRole.SupportManager => q.Where(t =>
                t.AssignedTeamId == teamId || t.AssignedTeamId == null),
            UserRole.Administrator => q,
            _ => q.Where(t => false)
        };
    public async Task<(IEnumerable<Ticket> Items, int Total)> GetFilteredAsync(TicketFilter f, string? userId, UserRole role, int? teamId)
    {
        var q = ApplySecurity(_db.Tickets.AsQueryable(), userId, role, teamId);
        if (f.Status.HasValue) q = q.Where(t => t.Status == f.Status);
        if (f.Priority.HasValue) q = q.Where(t => t.Priority == f.Priority);
        if (f.CategoryId.HasValue) q = q.Where(t => t.CategoryId == f.CategoryId);
        if (!string.IsNullOrEmpty(f.AssignedAgentId)) q = q.Where(t => t.AssignedAgentId == f.AssignedAgentId);
        if (!string.IsNullOrEmpty(f.CustomerId)) q = q.Where(t => t.CustomerId == f.CustomerId);
        if (f.DateFrom.HasValue) q = q.Where(t => t.CreatedAt >= f.DateFrom);
        if (f.DateTo.HasValue) q = q.Where(t => t.CreatedAt <= f.DateTo);

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(t => t.CreatedAt)
            .Skip((f.Page - 1) * f.PageSize).Take(f.PageSize).ToListAsync();
        return (items, total);
    }

    public async Task<Ticket?> GetByIdAsync(int id, string? userId, UserRole role, int? teamId)
        => await ApplySecurity(_db.Tickets.AsQueryable(), userId, role, teamId)
            .FirstOrDefaultAsync(t => t.Id == id);

    // --- CUSTOMER FEATURES ---
    public async Task<(bool Success, string Message)> CreateAsync(TicketCreateDto dto, string customerId)
    {
        if (string.IsNullOrWhiteSpace(dto.Subject) || dto.Subject.Length < 5)
            return (false, "Subject min 5 chars");
        if (string.IsNullOrWhiteSpace(dto.Description) || dto.Description.Length < 10)
            return (false, "Description min 10 chars");

        // ✅ AUTO-ASSIGN TEAM based on Category
        int? assignedTeam = dto.CategoryId switch
        {
            1 => 1,  // Technical → Team 1
            2 => null, // Billing → not auto-assigned yet
            3 => null, // General → not auto-assigned yet
            _ => null
        };

        var ticket = new Ticket
        {
            Subject = dto.Subject.Trim(),
            Description = dto.Description.Trim(),
            CategoryId = dto.CategoryId,
            Priority = dto.Priority,
            CustomerId = customerId,
            Status = TicketStatus.Open,
            AssignedTeamId = assignedTeam  // ✅ Auto-assigned!
        };
        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync();
        return (true, $"Ticket created: {ticket.ReferenceNumber} (Auto-assigned to Team {assignedTeam})");
    }

    public async Task<(bool Success, string Message)> AddCommentAsync(CommentCreateDto dto, string authorId, UserRole role)
    {
        if (dto.IsInternalNote && role == UserRole.Customer) return (false, "Not authorized for internal notes");
        var ticket = await GetByIdAsync(dto.TicketId, authorId, role, null);
        if (ticket == null) return (false, "Ticket not found");

        _db.Comments.Add(new TicketComment
        {
            TicketId = dto.TicketId,
            Content = dto.Content,
            IsInternalNote = dto.IsInternalNote,
            AuthorId = authorId
        });
        await _db.SaveChangesAsync();
        return (true, "Comment added");
    }

    public async Task<(bool Success, string Message)> UploadAttachmentAsync(AttachmentUploadDto dto, string uploaderId)
    {
        var ticket = await _db.Tickets.FindAsync(dto.TicketId);
        if (ticket == null || ticket.CustomerId != uploaderId) return (false, "Access denied");

        _db.Attachments.Add(new TicketAttachment
        {
            TicketId = dto.TicketId,
            FileName = dto.FileName,
            FilePath = dto.FilePath,
            UploadedByUserId = uploaderId
        });
        await _db.SaveChangesAsync();
        return (true, "File uploaded");
    }

    public async Task<(bool Success, string Message)> ReopenAsync(int ticketId, string customerId)
    {
        var ticket = await _db.Tickets.FindAsync(ticketId);
        if (ticket == null || ticket.CustomerId != customerId) return (false, "Access denied");
        if (ticket.Status is not (TicketStatus.Resolved or TicketStatus.Closed)) return (false, "Only resolved/closed can be reopened");

        ticket.Status = TicketStatus.Reopened;
        ticket.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (true, "Ticket reopened");
    }

    public async Task<(bool Success, string Message)> CloseAsync(int ticketId, string userId, UserRole role)
    {
        var ticket = await GetByIdAsync(ticketId, userId, role, null);
        if (ticket == null) return (false, "Ticket not found");
        if (ticket.Status is not TicketStatus.Resolved) return (false, "Only resolved tickets can be closed");

        ticket.Status = TicketStatus.Closed;
        ticket.ClosedAt = DateTime.UtcNow;
        ticket.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (true, "Ticket closed");
    }

    // --- AGENT + MANAGER FEATURES ---
    public async Task<(bool Success, string Message)> UpdateStatusAsync(int ticketId, TicketStatus newStatus, string? userId, UserRole role, int? teamId)
    {
        var ticket = await GetByIdAsync(ticketId, userId, role, teamId);
        if (ticket == null) return (false, "Ticket not found");
        if (!AllowedTransitions[ticket.Status].Contains(newStatus)) return (false, $"Cannot change from {ticket.Status} to {newStatus}");

        ticket.Status = newStatus;
        ticket.UpdatedAt = DateTime.UtcNow;
        if (newStatus == TicketStatus.Resolved) ticket.ResolvedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (true, "Status updated");
    }

    public async Task<(bool Success, string Message)> UpdatePriorityAsync(int ticketId, TicketPriority newPriority, string? userId, UserRole role, int? teamId)
    {
        if (role is UserRole.Customer) return (false, "Not authorized");
        var ticket = await GetByIdAsync(ticketId, userId, role, teamId);
        if (ticket == null) return (false, "Ticket not found");

        ticket.Priority = newPriority;
        ticket.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (true, "Priority updated");
    }

    public async Task<(bool Success, string Message)> AssignToSelfAsync(int ticketId, string agentId, int teamId)
    {
        var ticket = await _db.Tickets.FindAsync(ticketId);
        if (ticket == null || ticket.AssignedTeamId != teamId) return (false, "Ticket not in your team");
        if (ticket.Status is TicketStatus.Closed or TicketStatus.Cancelled) return (false, "Ticket already closed");

        ticket.AssignedAgentId = agentId;
        ticket.Status = TicketStatus.Assigned;
        ticket.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (true, "Ticket assigned to you");
    }

    public async Task<(bool Success, string Message)> ResolveAsync(int ticketId, string resolverId, UserRole role, int? teamId)
    {
        var ticket = await GetByIdAsync(ticketId, resolverId, role, teamId);
        if (ticket == null) return (false, "Ticket not found");
        if (ticket.Status is not (TicketStatus.Assigned or TicketStatus.InProgress)) return (false, "Cannot resolve in current state");

        ticket.Status = TicketStatus.Resolved;
        ticket.ResolvedAt = DateTime.UtcNow;
        ticket.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (true, "Ticket resolved");
    }

    // --- MANAGER + ADMIN FEATURES ---
    public async Task<(bool Success, string Message)> AssignAsync(TicketAssignDto dto, int assignerTeamId, UserRole role)
    {
        if (role is UserRole.Customer or UserRole.SupportAgent) return (false, "Not authorized");
        var ticket = await _db.Tickets.FindAsync(dto.TicketId);
        if (ticket == null) return (false, "Ticket not found");
        if (dto.TeamId.HasValue && dto.TeamId != assignerTeamId && role != UserRole.Administrator) return (false, "Can only assign to your team");

        ticket.AssignedTeamId = dto.TeamId;
        ticket.AssignedAgentId = dto.AgentId;
        ticket.Status = TicketStatus.Assigned;
        ticket.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (true, "Ticket assigned");
    }

    public async Task<(bool Success, string Message)> ReassignAsync(TicketAssignDto dto, int assignerTeamId, UserRole role)
        => await AssignAsync(dto, assignerTeamId, role);
}