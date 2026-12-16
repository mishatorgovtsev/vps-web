using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VPS.Web.Data;
using VPS.Web.Models;
using VPS.Web.Services;
using RequestEntity = VPS.Web.Models.Request;

namespace VPS.Web.Controllers;

/// <summary>Публичная форма заявки, доступна без авторизации.</summary>
[AllowAnonymous]
public class ApplyController : Controller
{
    private readonly AppDbContext _db;

    public ApplyController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = new ApplyViewModel();
        await FillWorkTypes(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ApplyViewModel model)
    {
        if (model.WorkTypeId > 0 &&
            !await _db.WorkTypes.AnyAsync(w => w.WorkTypeId == model.WorkTypeId))
        {
            ModelState.AddModelError(nameof(model.WorkTypeId), "Выберите вид работ из списка");
        }

        if (!ModelState.IsValid)
        {
            await FillWorkTypes(model);
            return View(model);
        }

        // Телефон уже проверен в ApplyViewModel.Validate
        PhoneHelper.TryNormalize(model.Phone, out var phone);

        var isLegal = model.ApplicantType == ApplicantTypes.Legal;

        var request = new RequestEntity
        {
            ApplicantType = model.ApplicantType,
            ApplicantName = model.ApplicantName.Trim(),
            ContactPerson = isLegal ? model.ContactPerson?.Trim() : null,
            Phone = phone,
            Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim(),
            ObjectAddress = model.ObjectAddress.Trim(),
            WorkTypeId = model.WorkTypeId,
            Comment = string.IsNullOrWhiteSpace(model.Comment) ? null : model.Comment.Trim(),
            CreatedAt = DateTime.Now,
            Status = RequestStatuses.New
        };

        _db.Requests.Add(request);
        await _db.SaveChangesAsync();

        TempData["RequestId"] = request.RequestId;
        return RedirectToAction(nameof(Success));
    }

    [HttpGet]
    public IActionResult Success()
    {
        // Номер хранится в TempData: при прямом заходе на страницу возвращаем на форму
        if (TempData["RequestId"] is not int requestId)
            return RedirectToAction(nameof(Index));

        return View(requestId);
    }

    private async Task FillWorkTypes(ApplyViewModel model)
    {
        var workTypes = await _db.WorkTypes.OrderBy(w => w.Name).ToListAsync();
        model.WorkTypes = workTypes
            .Select(w => new SelectListItem(w.Name, w.WorkTypeId.ToString()))
            .ToList();
    }
}