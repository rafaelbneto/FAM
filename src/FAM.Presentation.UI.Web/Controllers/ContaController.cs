using System.Security.Claims;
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
                return modelo.ReturnUrl is not null
                    ? LocalRedirect(modelo.ReturnUrl)
                    : RedirectToAction(nameof(HomeController.Index), "Home");
            }

            foreach (var erro in erros)
            {
                ModelState.AddModelError(erro.EmailDuplicado ? nameof(modelo.Email) : string.Empty, erro.Mensagem);
            }
        }

        modelo.Senha = string.Empty;
        modelo.ConfirmacaoSenha = string.Empty;
        ModelState.SetModelValue(nameof(modelo.Senha), null, null);
        ModelState.SetModelValue(nameof(modelo.ConfirmacaoSenha), null, null);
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

    [Authorize]
    [HttpGet("/minha-conta")]
    public async Task<IActionResult> MinhaConta()
    {
        var conta = await contas.BuscarAsync(UsuarioId);
        return conta is null ? NotFound() : View(new MinhaContaViewModel
        {
            Nome = conta.Nome,
            Email = conta.Email,
            EmailSalvo = conta.Email
        });
    }

    [Authorize]
    [HttpPost("/minha-conta")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MinhaConta([FromForm] MinhaContaViewModel modelo)
    {
        if (ModelState.IsValid)
        {
            var resultado = await contas.AtualizarDadosAsync(UsuarioId, modelo.Nome, modelo.Email, modelo.SenhaAtual);
            if (!resultado.ContaEncontrada)
                return NotFound();
            if (resultado.Erros.Count == 0)
                return VoltarParaConta("Dados da conta atualizados.");

            AdicionarErros(resultado.Erros);
        }

        var conta = await contas.BuscarAsync(UsuarioId);
        if (conta is null)
            return NotFound();

        modelo.EmailSalvo = conta.Email;
        modelo.SenhaAtual = null;
        ModelState.SetModelValue(nameof(modelo.SenhaAtual), null, null);
        return View(modelo);
    }

    [Authorize]
    [HttpGet("/minha-conta/senha")]
    public IActionResult AlterarSenha() => View(new AlterarSenhaViewModel());

    [Authorize]
    [HttpPost("/minha-conta/senha")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AlterarSenha([FromForm] AlterarSenhaViewModel modelo)
    {
        if (ModelState.IsValid)
        {
            var resultado = await contas.AlterarSenhaAsync(UsuarioId, modelo.SenhaAtual, modelo.NovaSenha);
            if (!resultado.ContaEncontrada)
                return NotFound();
            if (resultado.Erros.Count == 0)
                return VoltarParaConta("Senha alterada.");

            AdicionarErros(resultado.Erros);
        }

        ModelState.SetModelValue(nameof(modelo.SenhaAtual), null, null);
        ModelState.SetModelValue(nameof(modelo.NovaSenha), null, null);
        ModelState.SetModelValue(nameof(modelo.ConfirmacaoSenha), null, null);
        return View(new AlterarSenhaViewModel());
    }

    private void AdicionarErros(IEnumerable<ErroConta> erros)
    {
        foreach (var erro in erros)
            ModelState.AddModelError(erro.Campo?.ToString() ?? string.Empty, erro.Mensagem);
    }

    private RedirectToActionResult VoltarParaConta(string mensagem)
    {
        TempData["ContaMensagem"] = mensagem;
        return RedirectToAction(nameof(MinhaConta));
    }

    private string UsuarioId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private string? DestinoLocal(string? returnUrl) => Url.IsLocalUrl(returnUrl) ? returnUrl : null;
}
