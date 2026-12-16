using System.Security.Claims;

namespace VPS.Web.Services;

public static class UserClaimsExtensions
{
    public const string FullNameClaim = "full_name";
    public const string WorkerIdClaim = "worker_id";

    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    public static int? GetWorkerId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirst(WorkerIdClaim)?.Value, out var id) ? id : null;

    public static string GetFullName(this ClaimsPrincipal user) =>
        user.FindFirst(FullNameClaim)?.Value ?? user.Identity?.Name ?? "";
}