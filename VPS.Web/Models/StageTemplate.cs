namespace VPS.Web.Models;

public class StageTemplate
{
    public int TemplateId { get; set; }
    public int WorkTypeId { get; set; }
    public int OrderNumber { get; set; }
    public string Name { get; set; } = null!;
    public int DurationDays { get; set; }

    public WorkType WorkType { get; set; } = null!;
}