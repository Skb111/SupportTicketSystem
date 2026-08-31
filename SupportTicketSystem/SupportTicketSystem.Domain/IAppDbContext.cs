using Microsoft.EntityFrameworkCore;

namespace SupportTicketSystem.Domain;

public interface IAppDbContext
{
    DbSet<AppUser> Users { get; }
    DbSet<Ticket> Tickets { get; }
    DbSet<TicketCategory> Categories { get; }
    DbSet<Team> Teams { get; }
    DbSet<TicketComment> Comments { get; }
    DbSet<TicketAttachment> Attachments { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}