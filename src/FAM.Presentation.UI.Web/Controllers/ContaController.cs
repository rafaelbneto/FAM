using FAM.Application.Contas;
using FAM.Presentation.UI.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FAM.Presentation.UI.Web.Controllers;

public sealed class ContaController(IContaService contas) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Cadastro(string? returnUrl) =>
        View(nameof(Cadastro), new CadastroViewModel { ReturnUrl = DestinoLocal(returnUrl) });

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cadastro([FromForm] CadastroViewModel modelo)
    {
        modelo.ReturnUrl = DestinoLocal(modelo.ReturnUrl);
        ModelState.Remove(nameof(modelo.ReturnUrl));

        if (ModelState.IsValid)
        {
            var erros = await contas.CadastrarAsync(modelo.Nome, modelo.Email, modelo.Senha);
            if (erros.Count == 0)
            {
                TempData["ContaCriada"] = true;
                return RedirectToAction(nameof(Login), new { returnUrl = modelo.ReturnUrl });
            }

            foreach (var erro in erros)
            {
                ModelState.AddModelError(erro.EmailDuplicado ? nameof(modelo.Email) : string.Empty, erro.Mensagem);
            }
        }

        modelo.Senha = string.Empty;
        ModelState.SetModelValue(nameof(modelo.Senha), null, null);
        return View(nameof(Cadastro), modelo);
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl) =>
        View(nameof(Login), new LoginViewModel { ReturnUrl = DestinoLocal(returnUrl) });

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login([FromForm] LoginViewModel modelo)
    {
        modelo.ReturnUrl = DestinoLocal(modelo.ReturnUrl);
        ModelState.Remove(nameof(modelo.ReturnUrl));

        if (ModelState.IsValid)
        {
            if (await contas.EntrarAsync(modelo.Email, modelo.Senha))
            {
                if (modelo.ReturnUrl is not null)
                {
                    return LocalRedirect(modelo.ReturnUrl);
                }

                return RedirectToAction(nameof(HomeController.Index), "Home");
            }

            ModelState.AddModelError(string.Empty, "E-mail ou senha inválidos.");
        }

        modelo.Senha = string.Empty;
        ModelState.SetModelValue(nameof(modelo.Senha), null, null);
        return View(nameof(Login), modelo);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sair()
    {
        await contas.SairAsync();
        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    private string? DestinoLocal(string? returnUrl) => Url.IsLocalUrl(returnUrl) ? returnUrl : null;
}
