using BCrypt.Net;
using SupportTicketSystem.Domain;

namespace SupportTicketSystem.Infrastructure;

public static class SeedData
{
    public static async Task Initialize(IAppDbContext db)
    {
        if (db.Users.Any()) return;

        var passHash = BCrypt.Net.BCrypt.HashPassword("Test@1234");
        db.Users.AddRange(new[]
        {
            new AppUser { Email = "customer@test.com", FullName = "Test Customer", PasswordHash = passHash, Role = UserRole.Customer },
            new AppUser { Email = "agent@test.com", FullName = "Test Agent", PasswordHash = passHash, Role = UserRole.SupportAgent, TeamId = 1 },
            new AppUser { Email = "manager@test.com", FullName = "Test Manager", PasswordHash = passHash, Role = UserRole.SupportManager, TeamId = 1 },
            new AppUser { Email = "admin@test.com", FullName = "System Admin", PasswordHash = passHash, Role = UserRole.Administrator }
        });

        db.Categories.AddRange(new[]
        {
            new TicketCategory { Name = "Technical" },
            new TicketCategory { Name = "Billing" },
            new TicketCategory { Name = "General" }
        });

        await db.SaveChangesAsync();
    }
}