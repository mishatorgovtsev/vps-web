using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VPS.Web.Data;
using VPS.Web.Models;

namespace VPS.Web.Services;

public enum ProcessOutcome
{
    Success,
    NotFound,
    AlreadyProcessed,
    InvalidForeman,
    NoTemplate,
    ReasonRequired,
    ReasonTooLong
}

public record ProcessResult(ProcessOutcome Outcome, int? ProjectId = null)
{
    public bool Succeeded => Outcome == ProcessOutcome.Success;
}

/// <summary>
/// Обработка заявок менеджером: принять (с созданием проекта), отклонить, вернуть в «Новая».
/// Смена статуса делается условным UPDATE, поэтому две параллельные операции
/// над одной заявкой не могут обе завершиться успехом.
/// </summary>
public class RequestProcessingService
{
    private const int MaxReasonLength = 500;

    private readonly AppDbContext _db;

    public RequestProcessingService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Работающие сотрудники, у которых есть учётная запись с ролью прораба.</summary>
    public Task<List<Worker>> GetAvailableForemenAsync() =>
        _db.Workers
            .AsNoTracking()
            .Where(w => w.EmploymentStatus == EmploymentStatuses.Working
                        && w.Users.Any(u => u.Role == UserRoles.Foreman))
            .OrderBy(w => w.FullName)
            .ToListAsync();

    public async Task<ProcessResult> AcceptAsync(
        int requestId, int managerUserId, int? foremanId, DateTime? now = null)
    {
        var acceptedAt = now ?? DateTime.Now;

        if (foremanId.HasValue)
        {
            var foremanOk = await _db.Workers.AnyAsync(w =>
                w.WorkerId == foremanId.Value
                && w.EmploymentStatus == EmploymentStatuses.Working
                && w.Users.Any(u => u.Role == UserRoles.Foreman));

            if (!foremanOk)
                return new ProcessResult(ProcessOutcome.InvalidForeman);
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        // Шаг 1: условное обновление. Только один из конкурирующих менеджеров
        // получит affected = 1, остальные увидят, что заявка уже не «Новая».
        var affected = await _db.Requests
            .Where(r => r.RequestId == requestId && r.Status == RequestStatuses.New)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, RequestStatuses.Accepted)
                .SetProperty(r => r.ProcessedByUserId, (int?)managerUserId)
                .SetProperty(r => r.ProcessedAt, (DateTime?)acceptedAt));

        if (affected == 0)
            return await NoRowsResultAsync(requestId);

        // Шаг 2: этапы копируются из шаблона вида работ
        var workTypeId = await _db.Requests
            .Where(r => r.RequestId == requestId)
            .Select(r => r.WorkTypeId)
            .FirstAsync();

        var templates = await _db.StageTemplates
            .Where(t => t.WorkTypeId == workTypeId)
            .OrderBy(t => t.OrderNumber)
            .ToListAsync();

        if (templates.Count == 0)
        {
            await transaction.RollbackAsync();
            return new ProcessResult(ProcessOutcome.NoTemplate);
        }

        var project = new Project
        {
            RequestId = requestId,
            ForemanId = foremanId,
            AcceptedAt = acceptedAt,
            Status = ProjectStatuses.InProgress
        };

        // Плановая дата этапа = дата принятия + накопленная длительность этапов
        var plannedDate = DateOnly.FromDateTime(acceptedAt);
        foreach (var template in templates)
        {
            plannedDate = plannedDate.AddDays(template.DurationDays);
            project.Stages.Add(new ProjectStage
            {
                OrderNumber = template.OrderNumber,
                Name = template.Name,
                DurationDays = template.DurationDays,
                Status = StageStatuses.NotStarted,
                PlannedDate = plannedDate
            });
        }

        _db.Projects.Add(project);

        try
        {
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            // Сработал уникальный индекс project.request_id: проект уже создан другим менеджером
            _db.ChangeTracker.Clear();
            return new ProcessResult(ProcessOutcome.AlreadyProcessed);
        }

        return new ProcessResult(ProcessOutcome.Success, project.ProjectId);
    }

    public async Task<ProcessResult> RejectAsync(
        int requestId, int managerUserId, string? reason, DateTime? now = null)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return new ProcessResult(ProcessOutcome.ReasonRequired);

        var trimmed = reason.Trim();
        if (trimmed.Length > MaxReasonLength)
            return new ProcessResult(ProcessOutcome.ReasonTooLong);

        var processedAt = now ?? DateTime.Now;

        var affected = await _db.Requests
            .Where(r => r.RequestId == requestId && r.Status == RequestStatuses.New)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, RequestStatuses.Rejected)
                .SetProperty(r => r.RejectReason, (string?)trimmed)
                .SetProperty(r => r.ProcessedByUserId, (int?)managerUserId)
                .SetProperty(r => r.ProcessedAt, (DateTime?)processedAt));

        return affected == 0
            ? await NoRowsResultAsync(requestId)
            : new ProcessResult(ProcessOutcome.Success);
    }

    /// <summary>Возврат отклонённой заявки в «Новая». Принятую заявку вернуть нельзя.</summary>
    public async Task<ProcessResult> ReopenAsync(int requestId)
    {
        var affected = await _db.Requests
            .Where(r => r.RequestId == requestId && r.Status == RequestStatuses.Rejected)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, RequestStatuses.New)
                .SetProperty(r => r.RejectReason, (string?)null)
                .SetProperty(r => r.ProcessedByUserId, (int?)null)
                .SetProperty(r => r.ProcessedAt, (DateTime?)null));

        return affected == 0
            ? await NoRowsResultAsync(requestId)
            : new ProcessResult(ProcessOutcome.Success);
    }

    // Ни одна строка не обновилась: заявки нет или у неё уже другой статус
    private async Task<ProcessResult> NoRowsResultAsync(int requestId)
    {
        var exists = await _db.Requests.AnyAsync(r => r.RequestId == requestId);
        return new ProcessResult(exists ? ProcessOutcome.AlreadyProcessed : ProcessOutcome.NotFound);
    }
}