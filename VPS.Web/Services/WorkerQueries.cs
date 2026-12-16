using VPS.Web.Models;

namespace VPS.Web.Services;

public static class WorkerQueries
{
    /// <summary>Работающие сотрудники с учётной записью прораба.</summary>
    public static IQueryable<Worker> AvailableForemen(this IQueryable<Worker> workers) =>
        workers.Where(w => w.EmploymentStatus == EmploymentStatuses.Working
                           && w.Users.Any(u => u.Role == UserRoles.Foreman));
}