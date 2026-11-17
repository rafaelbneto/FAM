using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using FAM.Application.Lojas;
using FAM.Application.Produtos;
using FAM.Application.Imagens;
using FAM.Presentation.UI.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FAM.Presentation.UI.Web.Controllers;

[Authorize]
[Route("minha-loja")]
public sealed class LojaController(LojaService lojas, CatalogoService catalogo) : Controller
{
    private string UsuarioId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("cep")]
    public async Task<IActionResult> ConsultarCep(string? cep, [FromServices] IHttpClientFactory clientes,
        CancellationToken cancellationToken)
    {
        if (cep is null || !Regex.IsMatch(cep, @"\A[0-9]{8}\z"))
            return BadRequest();

        using var cliente = clientes.CreateClient("ViaCep");
        try
        {
            var endereco = await cliente.GetFromJsonAsync<EnderecoViaCep>($"{cep}/json/", cancellationToken);
            if (endereco is null || endereco.Erro.ValueKind == JsonValueKind.True ||
                endereco.Erro is { ValueKind: JsonValueKind.String } erro && erro.GetString() == "true")
                return NotFound();

            return Ok(new { endereco.Logradouro, endereco.Bairro, Cidade = endereco.Localidade, endereco.Uf });
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested &&
            exception is HttpRequestException or JsonException or OperationCanceledException)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }

    private sealed record EnderecoViaCep(string? Logradouro, string? Bairro, string? Localidade, string? Uf,
        JsonElement Erro);

    [HttpGet("/lojas/{slug}")]
    [AllowAnonymous]
    public async Task<IActionResult> Perfil(string slug, CancellationToken cancellationToken)
    {
        var loja = await lojas.BuscarPublicaAsync(slug, cancellationToken);
        return loja is null ? NotFound() : View(new PerfilVendedor(loja,
            await catalogo.ListarPublicadosDoVendedorAsync(loja.Id, cancellationToken)));
    }

    [HttpGet("")]
    [HttpGet("/meu-espaco", Name = "MeuEspaco")]
    public async Task<IActionResult> MinhaLoja(CancellationToken cancellationToken)
    {
        var loja = await lojas.BuscarMinhaLojaAsync(UsuarioId, cancellationToken);
        var produtos = loja is null ? [] : await catalogo.ListarParaPainelAsync(loja.Id, cancellationToken);
        return View(new PainelVendedor(loja, produtos));
    }

    [AllowAnonymous]
    [HttpGet("/fotos/perfis/{id:guid}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Foto(Guid id, CancellationToken ct)
    {
        var arquivo = await lojas.AbrirFotoAsync(id, ct);
        return arquivo is null ? NotFound() : File(arquivo, "image/jpeg");
    }

    [HttpGet("criar")]
    public async Task<IActionResult> Criar(CancellationToken cancellationToken)
    {
        return await lojas.BuscarMinhaLojaAsync(UsuarioId, cancellationToken) is null
            ? Formulario(new FormularioLoja())
            : RedirectToAction(nameof(MinhaLoja));
    }

    [HttpPost("criar")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Criar([FromForm] FormularioLoja perfil, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return Formulario(perfil);

        ResultadoLoja resultado;
        try
        {
            await using var foto = perfil.FotoPerfil?.OpenReadStream();
            resultado = await lojas.CriarAsync(UsuarioId, perfil.ParaComando(foto), cancellationToken);
        }
        catch (ImagemInvalidaException erro)
        {
            ModelState.AddModelError(string.Empty, erro.Message);
            return Formulario(perfil);
        }
        if (resultado == ResultadoLoja.LojaExistente)
            return VoltarParaLoja("Sua conta já tem um perfil de vendedor.");
        if (resultado == ResultadoLoja.Sucesso)
            return VoltarParaLoja("Seu perfil já está público.");

        ModelState.AddModelError(string.Empty, resultado == ResultadoLoja.DadosInvalidos
            ? "Confira os dados e os contatos selecionados para divulgação."
            : "Não foi possível salvar o perfil. Tente novamente.");
        return Formulario(perfil);
    }

    [HttpGet("editar/{id:guid}")]
    public async Task<IActionResult> Editar(Guid id, CancellationToken cancellationToken)
    {
        var loja = await lojas.BuscarMinhaLojaAsync(UsuarioId, cancellationToken);
        return loja is null || loja.Id != id ? NotFound() : Formulario(FormularioLoja.DaLoja(loja), id, loja.TemFoto);
    }

    [HttpPost("editar/{id:guid}")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Editar([FromRoute] Guid id, [FromForm] FormularioLoja perfil,
        CancellationToken cancellationToken)
    {
        if (!VersaoFormulario.Valida(perfil.Versao))
            return BadRequest();

        var loja = await lojas.BuscarMinhaLojaAsync(UsuarioId, cancellationToken);
        if (loja is null || loja.Id != id)
            return NotFound();
        if (!ModelState.IsValid)
            return Formulario(perfil, id, loja.TemFoto);

        ResultadoLoja resultado;
        try
        {
            await using var foto = perfil.FotoPerfil?.OpenReadStream();
            resultado = await lojas.EditarAsync(UsuarioId, id, perfil.ParaComando(foto), cancellationToken);
        }
        catch (ImagemInvalidaException erro)
        {
            ModelState.AddModelError(string.Empty, erro.Message);
            return Formulario(perfil, id, loja.TemFoto);
        }
        if (resultado == ResultadoLoja.NaoEncontrada)
            return NotFound();
        if (resultado == ResultadoLoja.Sucesso)
            return VoltarParaLoja("Perfil atualizado.");
        if (resultado == ResultadoLoja.AlteracaoConcorrente)
            return VoltarParaLoja("O perfil mudou durante a edição. Confira o estado atual antes de tentar novamente.");

        ModelState.AddModelError(string.Empty, resultado == ResultadoLoja.DadosInvalidos
            ? "Confira os dados e os contatos selecionados para divulgação."
            : "Não foi possível salvar o perfil. Tente novamente.");
        return Formulario(perfil, id, loja.TemFoto);
    }

    [HttpGet("excluir/{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancellationToken)
    {
        var loja = await lojas.BuscarMinhaLojaAsync(UsuarioId, cancellationToken);
        return loja is null || loja.Id != id ? NotFound() : View(loja);
    }

    [HttpPost("excluir/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmarExclusao([FromRoute] Guid id, [FromForm] string? versao,
        CancellationToken cancellationToken)
    {
        if (!VersaoFormulario.Valida(versao))
            return BadRequest();

        var resultado = await lojas.ExcluirAsync(UsuarioId, id, versao!, cancellationToken);
        return resultado switch
        {
            ResultadoLoja.Sucesso => VoltarParaLoja("Perfil excluído."),
            ResultadoLoja.NaoEncontrada => NotFound(),
            _ => VoltarParaLoja("Não foi possível excluir o perfil. Confira o estado atual antes de tentar novamente.")
        };
    }

    private ViewResult Formulario(FormularioLoja perfil, Guid? id = null, bool temFoto = false)
    {
        perfil.Id = id;
        perfil.TemFoto = temFoto;
        return View("Formulario", perfil);
    }

    private RedirectToRouteResult VoltarParaLoja(string mensagem)
    {
        TempData["LojaMensagem"] = mensagem;
        return RedirectToRoute("MeuEspaco");
    }
}
