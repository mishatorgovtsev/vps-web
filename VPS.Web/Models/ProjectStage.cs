namespace VPS.Web.Models;

public class ProjectStage
{
    public int StageId { get; set; }
    public int ProjectId { get; set; }
    public int OrderNumber { get; set; }
    public string Name { get; set; } = null!;
    public int DurationDays { get; set; }
    public string Status { get; set; } = StageStatuses.NotStarted;
    public DateOnly PlannedDate { get; set; }
    public DateOnly? ActualDate { get; set; }

    public Project Project { get; set; } = null!;
}