using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Infrastructure.Identity;
using SAUYMT.Infrastructure.Persistence;
using SAUYMT.Web.Models;

namespace SAUYMT.Web.Controllers;

public sealed class AccountController(SignInManager<ApplicationUser> signIn, UserManager<ApplicationUser> users, ClubDbContext db) : Controller
{
    [AllowAnonymous, HttpGet] public IActionResult Login(string? returnUrl) => View(new LoginModel { ReturnUrl = returnUrl });
    [AllowAnonymous, HttpPost, EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginModel input)
    {
        if (!ModelState.IsValid) return View(input);
        var user = await users.FindByEmailAsync(input.Email);
        if (user is not null && await db.Members.AnyAsync(x => x.Id == user.Id && x.IsActive))
        {
            var result = await signIn.PasswordSignInAsync(user, input.Password, input.RememberMe, lockoutOnFailure: true);
            if (result.Succeeded) return user.MustChangePassword ? RedirectToAction(nameof(ChangePassword)) : LocalRedirect(Url.IsLocalUrl(input.ReturnUrl) ? input.ReturnUrl! : "/");
        }
        ModelState.AddModelError("", "Giriş yapılamadı. Bilgilerinizi kontrol edin veya daha sonra tekrar deneyin.");
        return View(input);
    }
    [HttpPost] public async Task<IActionResult> Logout() { await signIn.SignOutAsync(); return RedirectToAction(nameof(Login)); }
    [HttpGet] public IActionResult ChangePassword() => View(new PasswordModel());
    [HttpPost] public async Task<IActionResult> ChangePassword(PasswordModel input)
    {
        if (!ModelState.IsValid) return View(input);
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        if (input.NewPassword == input.CurrentPassword) { ModelState.AddModelError("", "Yeni parola mevcut paroladan farklı olmalıdır."); return View(input); }
        var result = await users.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword);
        if (!result.Succeeded) { foreach (var error in result.Errors) ModelState.AddModelError("", error.Description); return View(input); }
        user.MustChangePassword = false;
        await users.UpdateAsync(user); await signIn.RefreshSignInAsync(user);
        TempData["Success"] = "Parolanız güncellendi.";
        return RedirectToAction("Index", "Home");
    }
    [HttpGet] public IActionResult Denied() { Response.StatusCode = 403; return View("Failure", new FailureModel("Bu alana erişim yetkiniz bulunmuyor.")); }
}
