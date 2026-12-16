namespace VPS.Web.Models;

public class WorkType
{
    public int WorkTypeId { get; set; }
    public string Name { get; set; } = null!;

    public ICollection<Request> Requests { get; set; } = new List<Request>();
    public ICollection<StageTemplate> StageTemplates { get; set; } = new List<StageTemplate>();
}