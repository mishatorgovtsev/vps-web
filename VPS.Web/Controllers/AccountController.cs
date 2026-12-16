using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VPS.Web.Data;
using VPS.Web.Models;
using VPS.Web.Services;

namespace VPS.Web.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _db;

    public AccountController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectByRole(User.IsInRole(UserRoles.Manager) ? UserRoles.Manager : UserRoles.Foreman);

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var login = model.Login.Trim();
        var user = await _db.Users
            .Include(u => u.Worker)
            .FirstOrDefaultAsync(u => u.Login == login);

        if (user == null || !PasswordHasher.Verify(model.Password, user.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "Неверный логин или пароль");
            return View(model);
        }

        if (user.Worker?.EmploymentStatus == EmploymentStatuses.Dismissed)
        {
            ModelState.AddModelError(string.Empty, "Учётная запись отключена");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.Login),
            new(ClaimTypes.Role, user.Role),
            new(UserClaimsExtensions.FullNameClaim, user.Worker?.FullName ?? user.Login)
        };
        if (user.WorkerId.HasValue)
            claims.Add(new Claim(UserClaimsExtensions.WorkerIdClaim, user.WorkerId.Value.ToString()));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = model.RememberMe });

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return LocalRedirect(model.ReturnUrl);

        return RedirectByRole(user.Role);
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet, AllowAnonymous]
    public IActionResult AccessDenied() => View();

    // Менеджер попадает в заявки, прораб — в свои проекты
    private IActionResult RedirectByRole(string role) =>
        role == UserRoles.Manager
            ? RedirectToAction("Index", "Requests")
            : RedirectToAction("Index", "Projects");
}