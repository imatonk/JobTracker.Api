using System.ComponentModel.DataAnnotations;
using JobTracker.Api.Models;

namespace JobTracker.Api.Dtos;

public class ApplicationCreateDto
{
    [Required]
    [MaxLength(200)]
    public string CompanyName { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string RoleTitle { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Source { get; set; } = string.Empty;

    [Required]
    public ApplicationStatus Status { get; set; }
}

public class ApplicationUpdateStatusDto
{
    [Required]
    public ApplicationStatus Status { get; set; }
}

public class ApplicationDto
{
    public int Id { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string RoleTitle { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public ApplicationStatus Status { get; set; }
    public DateTime AppliedDate { get; set; }
    public DateTime UpdatedDate { get; set; }
}

public class ApplicationStatsDto
{
    public Dictionary<ApplicationStatus, int> CountPerStatus { get; set; } = new();
    public List<MonthlyCountDto> CountPerMonth { get; set; } = new();
}

public class MonthlyCountDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public int Count { get; set; }
}
