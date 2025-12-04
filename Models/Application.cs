namespace JobTracker.Api.Models;

public enum ApplicationStatus
{
    Sent,       // Skickad
    Interview,  // Intervju
    Rejected,   // Avslag
    Offer       // Erbjudande
}

public class Application
{
    public int Id { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string RoleTitle { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty; // LinkedIn, Arbetsförmedlingen, etc.
    public ApplicationStatus Status { get; set; }
    public DateTime AppliedDate { get; set; }
    public DateTime UpdatedDate { get; set; }
}
