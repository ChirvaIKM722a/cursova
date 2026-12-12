using LightingScada.Data;
using LightingScada.Models;
using LightingScada.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LightingScada.Controllers;

[AllowAnonymous]
public class AccountController : Controller
{
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly ApplicationDbContext _db;

    public AccountController(
        SignInManager<IdentityUser> signInManager,
        UserManager<IdentityUser> userManager,
        ApplicationDbContext db)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _db = db;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) =>
        View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        // lockoutOnFailure: true — невдалі спроби збільшують AccessFailedCount
        var result = await _signInManager.PasswordSignInAsync(
            model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);

        // Журнал фіксує всі спроби входу — і вдалі, і невдалі
        var loginEvent = new LoginEvent
        {
            UserName = model.Email,
            Succeeded = result.Succeeded,
            Result = GetResultText(result),
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "",
            TimeUtc = DateTimeOffset.UtcNow
        };
        _db.LoginEvents.Add(loginEvent);
        await _db.SaveChangesAsync();

        if (result.Succeeded)
        {
            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return LocalRedirect(model.ReturnUrl);
            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut)
            return View("Lockout");

        ModelState.AddModelError("", "Невірний логін або пароль.");
        return View(model);
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = new IdentityUser { UserName = model.Email, Email = model.Email };
        var result = await _userManager.CreateAsync(user, model.Password);

        if (result.Succeeded)
        {
            // Принцип найменших привілеїв: новий користувач отримує роль Operator
            await _userManager.AddToRoleAsync(user, AppRoles.Operator);
            await _signInManager.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Index", "Home");
        }

        // Помилки політики паролів (довжина, цифра тощо)
        foreach (var error in result.Errors)
            ModelState.AddModelError("", error.Description);

        return View(model);
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Login");
    }

    // Повна назва типу: у просторі Mvc також є клас SignInResult
    private static string GetResultText(Microsoft.AspNetCore.Identity.SignInResult result)
    {
        if (result.Succeeded) return "Success";
        if (result.IsLockedOut) return "Locked out";
        if (result.IsNotAllowed) return "Not allowed";
        return "Wrong email or password";
    }
}
