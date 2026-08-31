namespace SupportTicketSystem.Domain;

public enum TicketPriority { Low, Medium, High, Critical }
public enum TicketStatus { Open, Assigned, InProgress, Resolved, Closed, Reopened, Cancelled }
public enum UserRole { Customer, SupportAgent, SupportManager, Administrator }