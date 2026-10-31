using System.Security.Claims;
using FAM.Application.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FAM.Presentation.UI.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class SellerController(IAccountService accounts) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var account = string.IsNullOrEmpty(userId) ? null : await accounts.GetAccountAsync(userId);
        if (account is null)
        {
            await accounts.LogoutAsync();
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Seller") });
        }

        return View(account);
    }
}
