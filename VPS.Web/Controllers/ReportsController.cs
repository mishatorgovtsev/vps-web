using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VPS.Web.Data;
using VPS.Web.Models;
using VPS.Web.Services;

namespace VPS.Web.Controllers;

[Authorize(Roles = UserRoles.Manager)]
public class ReportsController : Controller
{
    private const string ExcelContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly AppDbContext _db;

    public ReportsController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Excel-отчёт по проектам с теми же фильтрами, что и в списке проектов.</summary>
    [HttpGet]
    public async Task<IActionResult> Projects(string? status, bool overdueOnly)
    {
        status ??= ProjectListViewModel.AllStatuses;

        var query = _db.Projects
            .AsNoTracking()
            .Include(p => p.Request).ThenInclude(r => r.WorkType)
            .Include(p => p.Foreman)
            .Include(p => p.Stages)
            .AsQueryable();

        if (status != ProjectListViewModel.AllStatuses)
            query = query.Where(p => p.Status == status);

        var projects = await query.OrderBy(p => p.ProjectId).ToListAsync();

        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);

        if (overdueOnly)
            projects = projects.Where(p => p.IsOverdue(today)).ToList();

        var statusText = status == ProjectListViewModel.AllStatuses ? "все статусы" : $"статус «{status}»";
        var filterText = overdueOnly ? $"{statusText}, только просроченные" : statusText;

        var bytes = ProjectReportBuilder.Build(projects, now, filterText);
        var fileName = $"projects_report_{now:yyyyMMdd_HHmm}.xlsx";

        return File(bytes, ExcelContentType, fileName);
    }
}