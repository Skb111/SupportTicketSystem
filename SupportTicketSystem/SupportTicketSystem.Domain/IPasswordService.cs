namespace SupportTicketSystem.Domain;

public interface IPasswordService
{
    string Hash(string password);
    bool Verify(string password, string hash);
}
