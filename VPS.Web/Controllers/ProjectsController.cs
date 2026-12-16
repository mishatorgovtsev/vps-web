using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VPS.Web.Data;
using VPS.Web.Models;
using VPS.Web.Services;

namespace VPS.Web.Controllers;

[Authorize]
public class ProjectsController : Controller
{
    private readonly AppDbContext _db;
    private readonly ProjectService _projects;

    public ProjectsController(AppDbContext db, ProjectService projects)
    {
        _db = db;
        _projects = projects;
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    private bool IsForeman => User.IsInRole(UserRoles.Foreman);

    // -1 никогда не совпадёт с WorkerId: прораб без привязки к сотруднику ничего не увидит
    private int CurrentWorkerId => User.GetWorkerId() ?? -1;

    /// <summary>Проекты, доступные текущему пользователю: менеджеру все, прорабу только свои.</summary>
    private IQueryable<Project> ScopedProjects()
    {
        var query = _db.Projects
            .AsNoTracking()
            .Include(p => p.Request).ThenInclude(r => r.WorkType)
            .Include(p => p.Foreman)
            .Include(p => p.Stages)
            .AsQueryable();

        if (IsForeman)
        {
            var workerId = CurrentWorkerId;
            query = query.Where(p => p.ForemanId == workerId);
        }

        return query;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? status, bool overdueOnly)
    {
        status ??= ProjectListViewModel.AllStatuses;

        var query = ScopedProjects();
        if (status != ProjectListViewModel.AllStatuses)
            query = query.Where(p => p.Status == status);

        var projects = await query.ToListAsync();
        var today = Today;

        // Просрочка считается в памяти одним и тем же кодом (OverdueCalculator)
        var items = projects
            .Select(p => new ProjectListItem
            {
                ProjectId = p.ProjectId,
                RequestId = p.RequestId,
                ApplicantName = p.Request.ApplicantName,
                WorkTypeName = p.Request.WorkType.Name,
                ForemanName = p.Foreman?.FullName,
                Status = p.Status,
                Deadline = p.Deadline(),
                StagesDone = p.Stages.Count(s => s.Status == StageStatuses.Completed),
                StagesTotal = p.Stages.Count,
                IsOverdue = p.IsOverdue(today),
                DaysOverdue = p.MaxDaysOverdue(today)
            })
            .Where(i => !overdueOnly || i.IsOverdue)
            .OrderByDescending(i => i.IsOverdue)
            .ThenBy(i => i.Deadline)
            .ThenByDescending(i => i.ProjectId)
            .ToList();

        return View(new ProjectListViewModel
        {
            Status = status,
            OverdueOnly = overdueOnly,
            IsManager = !IsForeman,
            Items = items
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var project = await ScopedProjects().FirstOrDefaultAsync(p => p.ProjectId == id);
        if (project == null)
            return NotFound();

        var model = new ProjectDetailsViewModel
        {
            Project = project,
            Today = Today,
            IsManager = !IsForeman,
            CanEditStages = IsForeman && project.Status != ProjectStatuses.OnHold
        };

        if (!IsForeman)
        {
            var foremen = await _projects.GetAvailableForemenAsync();
            model.Foremen = foremen
                .Select(w => new SelectListItem(w.FullName, w.WorkerId.ToString(), w.WorkerId == project.ForemanId))
                .ToList();
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Overdue()
    {
        var projects = await ScopedProjects()
            .Where(p => p.Status != ProjectStatuses.Completed)
            .ToListAsync();

        var today = Today;

        var items = projects
            .SelectMany(p => p.Stages
                .Where(s => s.IsOverdue(today))
                .Select(s => new OverdueStageItem
                {
                    ProjectId = p.ProjectId,
                    ApplicantName = p.Request.ApplicantName,
                    WorkTypeName = p.Request.WorkType.Name,
                    ForemanName = p.Foreman?.FullName,
                    StageName = s.Name,
                    PlannedDate = s.PlannedDate,
                    DaysOverdue = s.DaysOverdue(today)
                }))
            .OrderByDescending(i => i.DaysOverdue)
            .ThenBy(i => i.ProjectId)
            .ToList();

        return View(new OverdueViewModel
        {
            IsManager = !IsForeman,
            ProjectsCount = projects.Count(p => p.IsOverdue(today)),
            Items = items
        });
    }

    [Authorize(Roles = UserRoles.Foreman)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStageStatus(int stageId, string? status)
    {
        var result = await _projects.ChangeStageStatusAsync(stageId, status, CurrentWorkerId);

        if (result.Outcome == ProjectOutcome.NotFound)
            return NotFound();
        if (result.Outcome == ProjectOutcome.Forbidden)
            return Forbid();

        return Finish(result, "Статус этапа обновлён");
    }

    [Authorize(Roles = UserRoles.Manager)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reassign(int id, int? foremanId)
    {
        var result = await _projects.ReassignForemanAsync(id, foremanId);

        if (result.Outcome == ProjectOutcome.NotFound)
            return NotFound();

        return Finish(result, "Ответственный прораб обновлён");
    }

    [Authorize(Roles = UserRoles.Manager)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Hold(int id)
    {
        var result = await _projects.SetOnHoldAsync(id, onHold: true);

        if (result.Outcome == ProjectOutcome.NotFound)
            return NotFound();

        return Finish(result, "Проект приостановлен");
    }

    [Authorize(Roles = UserRoles.Manager)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Resume(int id)
    {
        var result = await _projects.SetOnHoldAsync(id, onHold: false);

        if (result.Outcome == ProjectOutcome.NotFound)
            return NotFound();

        return Finish(result, "Проект возобновлён");
    }

    private IActionResult Finish(ProjectResult result, string successMessage)
    {
        if (result.Succeeded)
            TempData["Success"] = successMessage;
        else
            TempData["Error"] = ErrorText(result.Outcome);

        return result.ProjectId is int projectId
            ? RedirectToAction(nameof(Details), new { id = projectId })
            : RedirectToAction(nameof(Index));
    }

    private static string ErrorText(ProjectOutcome outcome) => outcome switch
    {
        ProjectOutcome.InvalidStatus => "Недопустимый статус этапа",
        ProjectOutcome.InvalidForeman => "Выбран недоступный прораб",
        ProjectOutcome.WrongState => "Операция недоступна в текущем статусе проекта",
        _ => "Не удалось выполнить операцию"
    };
}