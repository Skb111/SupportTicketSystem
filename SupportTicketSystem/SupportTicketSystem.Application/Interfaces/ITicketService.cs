using SupportTicketSystem.Domain;

namespace SupportTicketSystem.Application;

public class TicketFilter
{
    public TicketStatus? Status { get; set; }
    public TicketPriority? Priority { get; set; }
    public int? CategoryId { get; set; }
    public string? AssignedAgentId { get; set; }
    public string? CustomerId { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class TicketCreateDto
{
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public TicketPriority Priority { get; set; }
}

public class CommentCreateDto
{
    public int TicketId { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool IsInternalNote { get; set; } // Hidden from Customers
}

public class AttachmentUploadDto
{
    public int TicketId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
}

public class TicketAssignDto
{
    public int TicketId { get; set; }
    public string? AgentId { get; set; } // Assign to specific agent
    public int? TeamId { get; set; } // Assign to entire team
}

public interface ITicketService
{
    // Common
    Task<(IEnumerable<Ticket> Items, int Total)> GetFilteredAsync(TicketFilter filter, string? userId, UserRole role, int? teamId);
    Task<Ticket?> GetByIdAsync(int id, string? userId, UserRole role, int? teamId);

    // Customer
    Task<(bool Success, string Message)> CreateAsync(TicketCreateDto dto, string customerId);
    Task<(bool Success, string Message)> AddCommentAsync(CommentCreateDto dto, string authorId, UserRole role);
    Task<(bool Success, string Message)> UploadAttachmentAsync(AttachmentUploadDto dto, string uploaderId);
    Task<(bool Success, string Message)> ReopenAsync(int ticketId, string customerId);
    Task<(bool Success, string Message)> CloseAsync(int ticketId, string userId, UserRole role);

    // Agent + Manager
    Task<(bool Success, string Message)> UpdateStatusAsync(int ticketId, TicketStatus newStatus, string? userId, UserRole role, int? teamId);
    Task<(bool Success, string Message)> UpdatePriorityAsync(int ticketId, TicketPriority newPriority, string? userId, UserRole role, int? teamId);
    Task<(bool Success, string Message)> AssignToSelfAsync(int ticketId, string agentId, int teamId);
    Task<(bool Success, string Message)> ResolveAsync(int ticketId, string resolverId, UserRole role, int? teamId);

    // Manager + Admin
    Task<(bool Success, string Message)> AssignAsync(TicketAssignDto dto, int assignerTeamId, UserRole role);
    Task<(bool Success, string Message)> ReassignAsync(TicketAssignDto dto, int assignerTeamId, UserRole role);
}