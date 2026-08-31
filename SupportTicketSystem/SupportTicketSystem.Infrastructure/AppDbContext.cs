using Microsoft.EntityFrameworkCore;
using SupportTicketSystem.Domain;

namespace SupportTicketSystem.Infrastructure;



public class AppDbContext : DbContext, Domain.IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> o) : base(o) { }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketCategory> Categories => Set<TicketCategory>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TicketComment> Comments => Set<TicketComment>();
    public DbSet<TicketAttachment> Attachments => Set<TicketAttachment>(); // ADD THIS LINE

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Ticket>()
          .Property(t => t.ReferenceNumber)
          .HasComputedColumnSql("'TKT-' + CONVERT(NVARCHAR(10), Id)", stored: true);
    }
}
