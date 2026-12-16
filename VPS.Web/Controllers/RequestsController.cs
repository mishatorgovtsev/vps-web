using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VPS.Web.Data;
using VPS.Web.Models;
using VPS.Web.Services;

namespace VPS.Web.Controllers;

[Authorize(Roles = UserRoles.Manager)]
public class RequestsController : Controller
{
    private readonly AppDbContext _db;
    private readonly RequestProcessingService _processing;

    public RequestsController(AppDbContext db, RequestProcessingService processing)
    {
        _db = db;
        _processing = processing;
    }

    // По умолчанию показываем новые заявки; status=all показывает все
    [HttpGet]
    public async Task<IActionResult> Index(string? status, int? workTypeId)
    {
        status ??= RequestStatuses.New;

        var query = _db.Requests.AsNoTracking().AsQueryable();

        if (status != RequestListViewModel.AllStatuses)
            query = query.Where(r => r.Status == status);

        if (workTypeId.HasValue)
            query = query.Where(r => r.WorkTypeId == workTypeId.Value);

        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.RequestId)
            .Select(r => new RequestListItem
            {
                RequestId = r.RequestId,
                CreatedAt = r.CreatedAt,
                ApplicantName = r.ApplicantName,
                ApplicantType = r.ApplicantType,
                WorkTypeName = r.WorkType.Name,
                Phone = r.Phone,
                Status = r.Status
            })
            .ToListAsync();

        var workTypes = await _db.WorkTypes.AsNoTracking().OrderBy(w => w.Name).ToListAsync();

        var model = new RequestListViewModel
        {
            Status = status,
            WorkTypeId = workTypeId,
            Items = items,
            WorkTypes = workTypes
                .Select(w => new SelectListItem(w.Name, w.WorkTypeId.ToString(), w.WorkTypeId == workTypeId))
                .ToList()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var request = await _db.Requests
            .AsNoTracking()
            .Include(r => r.WorkType)
            .Include(r => r.ProcessedByUser).ThenInclude(u => u!.Worker)
            .Include(r => r.Project).ThenInclude(p => p!.Foreman)
            .Include(r => r.Project).ThenInclude(p => p!.Stages)
            .FirstOrDefaultAsync(r => r.RequestId == id);

        if (request == null)
            return NotFound();

        var model = new RequestDetailsViewModel
        {
            Request = request,
            ProcessedByName = request.ProcessedByUser?.Worker?.FullName ?? request.ProcessedByUser?.Login
        };

        if (request.Status == RequestStatuses.New)
        {
            var foremen = await _processing.GetAvailableForemenAsync();
            model.Foremen = foremen
                .Select(w => new SelectListItem(w.FullName, w.WorkerId.ToString()))
                .ToList();
        }

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int id, int? foremanId)
    {
        var result = await _processing.AcceptAsync(id, User.GetUserId(), foremanId);
        return Finish(id, result, $"Заявка принята, создан проект № {result.ProjectId}");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? reason)
    {
        var result = await _processing.RejectAsync(id, User.GetUserId(), reason);
        return Finish(id, result, "Заявка отклонена");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reopen(int id)
    {
        var result = await _processing.ReopenAsync(id);
        return Finish(id, result, "Заявка возвращена в статус «Новая»");
    }

    private IActionResult Finish(int id, ProcessResult result, string successMessage)
    {
        if (result.Outcome == ProcessOutcome.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = successMessage;
        else
            TempData["Error"] = ErrorText(result.Outcome);

        return RedirectToAction(nameof(Details), new { id });
    }

    private static string ErrorText(ProcessOutcome outcome) => outcome switch
    {
        ProcessOutcome.AlreadyProcessed => "Заявка уже обработана",
        ProcessOutcome.InvalidForeman => "Выбран недоступный прораб",
        ProcessOutcome.NoTemplate => "Для этого вида работ не настроен шаблон этапов",
        ProcessOutcome.ReasonRequired => "Укажите причину отклонения",
        ProcessOutcome.ReasonTooLong => "Причина отклонения не должна быть длиннее 500 символов",
        _ => "Не удалось выполнить операцию"
    };
}