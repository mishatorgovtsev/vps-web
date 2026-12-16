namespace VPS.Web.Models;

public class Request
{
    public int RequestId { get; set; }

    public string ApplicantType { get; set; } = ApplicantTypes.Individual;
    public string ApplicantName { get; set; } = null!;
    public string? ContactPerson { get; set; }
    public string Phone { get; set; } = null!;
    public string? Email { get; set; }

    public string ObjectAddress { get; set; } = null!;
    public int WorkTypeId { get; set; }
    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string Status { get; set; } = RequestStatuses.New;
    public string? RejectReason { get; set; }
    public int? ProcessedByUserId { get; set; }
    public DateTime? ProcessedAt { get; set; }

    public WorkType WorkType { get; set; } = null!;
    public User? ProcessedByUser { get; set; }
    public Project? Project { get; set; }
}