using System.Security.Claims;
using FAM.Application.Imagens;
using FAM.Application.Lojas;
using FAM.Application.Produtos;
using FAM.Presentation.UI.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FAM.Presentation.UI.Web.Controllers;

[Authorize]
[Route("meu-espaco/produtos")]
[AutoValidateAntiforgeryToken]
public sealed class ProdutoController(CatalogoService catalogo, LojaService lojas) : Controller
{
    private string UsuarioId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [AllowAnonymous]
    [HttpGet("/produtos/{id:guid}")]
    public async Task<IActionResult> Detalhe(Guid id, CancellationToken ct)
    {
        var produto = await catalogo.BuscarDetalheAsync(id, ct);
        return produto is null ? NotFound() : View(produto);
    }

    [AllowAnonymous]
    [HttpGet("/fotos/produtos/{id:guid}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Foto(Guid id, CancellationToken ct)
    {
        var arquivo = await catalogo.AbrirFotoAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier), ct);
        return arquivo is null ? NotFound() : File(arquivo, "image/jpeg");
    }

    [HttpGet("novo")]
    public async Task<IActionResult> Novo(CancellationToken ct) =>
        await lojas.BuscarMinhaLojaAsync(UsuarioId, ct) is null
            ? RedirectToRoute("MeuEspaco")
            : View("Formulario", new FormularioProduto());

    [HttpPost("novo")]
    [RequestSizeLimit(28 * 1024 * 1024)]
    public Task<IActionResult> Novo(FormularioProduto formulario, CancellationToken ct) =>
        SalvarAsync(null, formulario, ct);

    [HttpGet("{id:guid}/editar")]
    public async Task<IActionResult> Editar(Guid id, CancellationToken ct)
    {
        var produto = await catalogo.BuscarEdicaoAsync(id, UsuarioId, ct);
        return produto is null ? NotFound() : View("Formulario", FormularioProduto.DaEdicao(produto));
    }

    [HttpPost("{id:guid}/editar")]
    [RequestSizeLimit(28 * 1024 * 1024)]
    public Task<IActionResult> Editar([FromRoute] Guid id, FormularioProduto formulario, CancellationToken ct) =>
        SalvarAsync(id, formulario, ct);

    [HttpPost("{id:guid}/publicacao")]
    public async Task<IActionResult> Publicacao([FromRoute] Guid id, [FromForm] bool? publicado, CancellationToken ct)
    {
        if (!ModelState.IsValid || publicado is null)
            return BadRequest();

        return Finalizar(await catalogo.MudarPublicacaoAsync(id, UsuarioId, publicado.Value, ct),
            publicado.Value ? "Produto publicado." : "Produto pausado.");
    }

    [HttpGet("{id:guid}/excluir")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken ct)
    {
        var produto = await catalogo.BuscarEdicaoAsync(id, UsuarioId, ct);
        return produto is null ? NotFound() : View(produto);
    }

    [HttpPost("{id:guid}/excluir")]
    public async Task<IActionResult> ConfirmarExclusao([FromRoute] Guid id, CancellationToken ct) =>
        Finalizar(await catalogo.ExcluirAsync(id, UsuarioId, ct), "Produto excluído.");

    private async Task<IActionResult> SalvarAsync(Guid? id, FormularioProduto formulario, CancellationToken ct)
    {
        formulario.Id = id;
        if (id.HasValue)
        {
            var existente = await catalogo.BuscarEdicaoAsync(id.Value, UsuarioId, ct);
            if (existente is null)
                return NotFound();
            formulario.FotosAtuais = existente.Fotos;
        }

        if (!ModelState.IsValid)
            return View("Formulario", formulario);

        if (formulario.Arquivos.Count > 5)
        {
            ModelState.AddModelError(nameof(formulario.Arquivos), "Envie até cinco fotos.");
            return View("Formulario", formulario);
        }

        var ordem = formulario.OrdemFotos?.Split(',', StringSplitOptions.RemoveEmptyEntries) ?? [];
        if (!ordem.Any(chave => chave.StartsWith("nova-", StringComparison.Ordinal)))
            ordem = ordem.Concat(Enumerable.Range(0, formulario.Arquivos.Count).Select(i => $"nova-{i}")).ToArray();

        try
        {
            var arquivos = formulario.Arquivos.Select<IFormFile, Func<Stream>>(file => file.OpenReadStream).ToArray();
            var resultado = await catalogo.SalvarAsync(id, UsuarioId, formulario, ordem, arquivos, formulario.Versao, ct);
            if (resultado != ResultadoProduto.FotosInvalidas)
                return Finalizar(resultado, id.HasValue ? "Produto atualizado." : "Produto publicado.");

            ModelState.AddModelError(nameof(formulario.Arquivos), "Selecione de uma a cinco fotos válidas.");
        }
        catch (ImagemInvalidaException erro)
        {
            ModelState.AddModelError(nameof(formulario.Arquivos), erro.Message);
        }

        return View("Formulario", formulario);
    }

    private IActionResult Finalizar(ResultadoProduto resultado, string mensagem)
    {
        if (resultado == ResultadoProduto.NaoEncontrado)
            return NotFound();

        TempData["LojaMensagem"] = resultado == ResultadoProduto.Sucesso
            ? mensagem : "O produto foi alterado em outra sessão. Confira o estado atual antes de tentar novamente.";
        return RedirectToRoute("MeuEspaco");
    }
}
