using FAM.Application.Accounts;
using FAM.Presentation.UI.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FAM.Presentation.UI.Web.Controllers;

[AutoValidateAntiforgeryToken]
public class AccountController(IAccountService accounts) : Controller
{
    [HttpGet]
    public IActionResult Register() => User.Identity?.IsAuthenticated == true
        ? RedirectToAction("Index", "Seller") : View(new RegisterViewModel());

    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Seller");

        if (ModelState.IsValid)
        {
            var result = await accounts.RegisterAsync(model.Email, model.Password);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Bem-vindo ao Feito à Mão! Sua conta foi criada.";
                return RedirectToAction("Index", "Seller");
            }
            AddErrors(result);
        }

        model.Password = model.ConfirmPassword = string.Empty;
        return View(model);
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) => User.Identity?.IsAuthenticated == true
        ? RedirectToAction("Index", "Seller") : View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Seller");
        if (ModelState.IsValid)
        {
            var result = await accounts.LoginAsync(model.Email, model.Password);
            if (result.Succeeded)
                return Url.IsLocalUrl(model.ReturnUrl)
                    ? LocalRedirect(model.ReturnUrl!) : RedirectToAction("Index", "Seller");
            AddErrors(result);
        }
        model.Password = string.Empty;
        return View(model);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await accounts.LogoutAsync();
        return RedirectToAction("Index", "Home");
    }

    private void AddErrors(AccountResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(error.Code == "DuplicateEmail" ? "Email" : string.Empty, error.Message);
    }
}
