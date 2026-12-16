namespace VPS.Web.Models;

public class Worker
{
    public int WorkerId { get; set; }
    public string FullName { get; set; } = null!;
    public string? Position { get; set; }
    public string? Phone { get; set; }
    public string EmploymentStatus { get; set; } = EmploymentStatuses.Working;

    public ICollection<User> Users { get; set; } = new List<User>();
    public ICollection<Project> Projects { get; set; } = new List<Project>();
}