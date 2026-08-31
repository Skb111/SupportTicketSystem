using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SupportTicketSystem.Domain;

public class AppUser
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    [Required] public string FullName { get; set; } = string.Empty;
    [Required][EmailAddress] public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public int? TeamId { get; set; }
}

public class TicketCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class Team
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class Ticket
{
    public int Id { get; set; }
    [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
    public string ReferenceNumber { get; set; } = string.Empty;
    [Required][StringLength(200)] public string Subject { get; set; } = string.Empty;
    [Required] public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public string CustomerId { get; set; } = string.Empty;
    public int? AssignedTeamId { get; set; }
    public string? AssignedAgentId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ClosedAt { get; set; }

    public bool IsSlaBreached => Status is not (TicketStatus.Resolved or TicketStatus.Closed or TicketStatus.Cancelled)
        && DateTime.UtcNow - CreatedAt > Priority switch
        {
            TicketPriority.Critical => TimeSpan.FromHours(4),
            TicketPriority.High => TimeSpan.FromHours(8),
            TicketPriority.Medium => TimeSpan.FromHours(24),
            TicketPriority.Low => TimeSpan.FromHours(72),
            _ => TimeSpan.FromHours(72)
        };
}

public class TicketComment
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string AuthorId { get; set; } = string.Empty;
    public bool IsInternalNote { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// --- ADD THIS NEW CLASS ---
public class TicketAttachment
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string UploadedByUserId { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}