namespace VPS.Web.Models;

public class User
{
    public int UserId { get; set; }
    public string Login { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string Role { get; set; } = null!;
    public int? WorkerId { get; set; }

    public Worker? Worker { get; set; }
}