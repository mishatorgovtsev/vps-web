using Microsoft.EntityFrameworkCore;
using VPS.Web.Data;
using VPS.Web.Models;

namespace VPS.Web.Services;

public enum ProjectOutcome
{
    Success,
    NotFound,
    Forbidden,
    InvalidStatus,
    InvalidForeman,
    WrongState
}

public record ProjectResult(ProjectOutcome Outcome, int? ProjectId = null)
{
    public bool Succeeded => Outcome == ProjectOutcome.Success;
}

/// <summary>Операции над проектами и этапами: смена статуса этапа, переназначение прораба, приостановка.</summary>
public class ProjectService
{
    private static readonly string[] AllStageStatuses =
    {
        StageStatuses.NotStarted,
        StageStatuses.InProgress,
        StageStatuses.Completed
    };

    private readonly AppDbContext _db;

    public ProjectService(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<Worker>> GetAvailableForemenAsync() =>
        _db.Workers.AsNoTracking().AvailableForemen().OrderBy(w => w.FullName).ToListAsync();

    /// <summary>
    /// Прораб меняет статус этапа своего проекта.
    /// Дата факта ставится при «Завершён» и сбрасывается при возврате назад.
    /// Проект становится «Завершён», когда завершены все этапы.
    /// </summary>
    public async Task<ProjectResult> ChangeStageStatusAsync(
        int stageId, string? newStatus, int foremanWorkerId, DateTime? now = null)
    {
        if (newStatus == null || !AllStageStatuses.Contains(newStatus))
            return new ProjectResult(ProjectOutcome.InvalidStatus);

        var stage = await _db.ProjectStages
            .Include(s => s.Project).ThenInclude(p => p.Stages)
            .FirstOrDefaultAsync(s => s.StageId == stageId);

        if (stage == null)
            return new ProjectResult(ProjectOutcome.NotFound);

        var project = stage.Project;

        // Менять этапы может только ответственный прораб этого проекта
        if (project.ForemanId != foremanWorkerId)
            return new ProjectResult(ProjectOutcome.Forbidden, project.ProjectId);

        if (project.Status == ProjectStatuses.OnHold)
            return new ProjectResult(ProjectOutcome.WrongState, project.ProjectId);

        if (stage.Status == newStatus)
            return new ProjectResult(ProjectOutcome.Success, project.ProjectId);

        var moment = now ?? DateTime.Now;

        stage.Status = newStatus;
        stage.ActualDate = newStatus == StageStatuses.Completed
            ? DateOnly.FromDateTime(moment)
            : null;

        if (project.Stages.All(s => s.Status == StageStatuses.Completed))
        {
            project.Status = ProjectStatuses.Completed;
            project.CompletedAt ??= moment;
        }
        else if (project.Status == ProjectStatuses.Completed)
        {
            project.Status = ProjectStatuses.InProgress;
            project.CompletedAt = null;
        }

        await _db.SaveChangesAsync();
        return new ProjectResult(ProjectOutcome.Success, project.ProjectId);
    }

    /// <summary>Менеджер назначает или меняет прораба (null: снять назначение).</summary>
    public async Task<ProjectResult> ReassignForemanAsync(int projectId, int? foremanId)
    {
        if (foremanId.HasValue)
        {
            var id = foremanId.Value;
            var ok = await _db.Workers.AvailableForemen().AnyAsync(w => w.WorkerId == id);
            if (!ok)
                return new ProjectResult(ProjectOutcome.InvalidForeman, projectId);
        }

        var project = await _db.Projects.FindAsync(projectId);
        if (project == null)
            return new ProjectResult(ProjectOutcome.NotFound);

        project.ForemanId = foremanId;
        await _db.SaveChangesAsync();
        return new ProjectResult(ProjectOutcome.Success, projectId);
    }

    /// <summary>Приостановить (В работе → Приостановлен) или возобновить проект.</summary>
    public async Task<ProjectResult> SetOnHoldAsync(int projectId, bool onHold)
    {
        var project = await _db.Projects.FindAsync(projectId);
        if (project == null)
            return new ProjectResult(ProjectOutcome.NotFound);

        var expected = onHold ? ProjectStatuses.InProgress : ProjectStatuses.OnHold;
        if (project.Status != expected)
            return new ProjectResult(ProjectOutcome.WrongState, projectId);

        project.Status = onHold ? ProjectStatuses.OnHold : ProjectStatuses.InProgress;
        await _db.SaveChangesAsync();
        return new ProjectResult(ProjectOutcome.Success, projectId);
    }
}