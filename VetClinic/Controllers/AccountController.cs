using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Models.Entities;
using VetClinic.Models.ViewModels;

namespace VetClinic.Controllers;

public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : Controller
{
    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(model);

        var result = await signInManager.PasswordSignInAsync(
            model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        // Open redirect saldırısını önlemek için yalnızca uygulama içi adreslere yönlendir
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        // Rolüne göre çalışma ekranına
        var user = await userManager.FindByEmailAsync(model.Email);
        if (user is not null && await userManager.IsInRoleAsync(user, Roles.Admin))
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        if (user is not null && await userManager.IsInRoleAsync(user, Roles.Veterinarian))
            return RedirectToAction("Index", "Appointments", new { area = "Vet" });
        return RedirectToAction("Index", "Appointments", new { area = "" });
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Register() => View();

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            PhoneNumber = model.PhoneNumber
        };

        var result = await userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                var message = error.Code == "DuplicateUserName" || error.Code == "DuplicateEmail"
                    ? "Bu e-posta adresi zaten kayıtlı."
                    : error.Description;
                ModelState.AddModelError(string.Empty, message);
            }
            return View(model);
        }

        // Kayıt olan herkes "Üye" (hayvan sahibi) rolünü alır. Veteriner hesaplarını Admin oluşturur.
        await userManager.AddToRoleAsync(user, Roles.Member);
        await signInManager.SignInAsync(user, isPersistent: false);

        TempData["Success"] = "Kaydınız oluşturuldu. Hoş geldiniz!";
        return RedirectToAction("Index", "Home");
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet, AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
