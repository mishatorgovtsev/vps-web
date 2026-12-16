namespace VPS.Web.Models;

public class Project
{
    public int ProjectId { get; set; }
    public int RequestId { get; set; }
    public int? ForemanId { get; set; }
    public DateTime AcceptedAt { get; set; } = DateTime.Now;
    public string Status { get; set; } = ProjectStatuses.InProgress;
    public DateTime? CompletedAt { get; set; }

    public Request Request { get; set; } = null!;
    public Worker? Foreman { get; set; }
    public ICollection<ProjectStage> Stages { get; set; } = new List<ProjectStage>();
}