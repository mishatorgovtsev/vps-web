using Microsoft.AspNetCore.Mvc.Rendering;

namespace VPS.Web.Models;

public class ProjectListViewModel
{
    public const string AllStatuses = "all";

    public string Status { get; set; } = AllStatuses;
    public bool OverdueOnly { get; set; }
    public bool IsManager { get; set; }
    public List<ProjectListItem> Items { get; set; } = new();
}

public class ProjectListItem
{
    public int ProjectId { get; set; }
    public int RequestId { get; set; }
    public string ApplicantName { get; set; } = "";
    public string WorkTypeName { get; set; } = "";
    public string? ForemanName { get; set; }
    public string Status { get; set; } = "";
    public DateOnly? Deadline { get; set; }
    public int StagesDone { get; set; }
    public int StagesTotal { get; set; }
    public bool IsOverdue { get; set; }
    public int DaysOverdue { get; set; }
}

public class ProjectDetailsViewModel
{
    public Project Project { get; set; } = null!;
    public DateOnly Today { get; set; }
    public bool IsManager { get; set; }
    public bool CanEditStages { get; set; }
    public List<SelectListItem> Foremen { get; set; } = new();
}

public class OverdueStageItem
{
    public int ProjectId { get; set; }
    public string ApplicantName { get; set; } = "";
    public string WorkTypeName { get; set; } = "";
    public string? ForemanName { get; set; }
    public string StageName { get; set; } = "";
    public DateOnly PlannedDate { get; set; }
    public int DaysOverdue { get; set; }
}

public class OverdueViewModel
{
    public bool IsManager { get; set; }
    public int ProjectsCount { get; set; }
    public List<OverdueStageItem> Items { get; set; } = new();
}