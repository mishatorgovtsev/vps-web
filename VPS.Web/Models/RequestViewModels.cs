using Microsoft.AspNetCore.Mvc.Rendering;

namespace VPS.Web.Models;

public class RequestListViewModel
{
    public const string AllStatuses = "all";

    public string Status { get; set; } = RequestStatuses.New;
    public int? WorkTypeId { get; set; }
    public List<SelectListItem> WorkTypes { get; set; } = new();
    public List<RequestListItem> Items { get; set; } = new();
}

public class RequestListItem
{
    public int RequestId { get; set; }
    public DateTime CreatedAt { get; set; }
    public string ApplicantName { get; set; } = "";
    public string ApplicantType { get; set; } = "";
    public string WorkTypeName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Status { get; set; } = "";
}

public class RequestDetailsViewModel
{
    public Request Request { get; set; } = null!;
    public string? ProcessedByName { get; set; }
    public List<SelectListItem> Foremen { get; set; } = new();
}