using System.Security.Claims;
using FAM.Application.Avaliacoes;
using FAM.Application.Denuncias;
using FAM.Application.Imagens;
using FAM.Application.Lojas;
using FAM.Application.Produtos;
using FAM.Presentation.UI.Web.Models;
using Microsoft.AspNetCore.Authorization;
using FAM.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FAM.Presentation.UI.Web.Controllers;

[Authorize]
[Route("meu-espaco/produtos")]
[AutoValidateAntiforgeryToken]
public sealed class ProdutoController(CatalogoService catalogo, LojaService lojas) : Controller
{
    private string UsuarioId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [AllowAnonymous]
    [HttpGet("/produtos/{id:guid}")]
    public async Task<IActionResult> Detalhe(Guid id, [FromServices] AvaliacaoService avaliacoes, CancellationToken ct)
    {
        var produto = await catalogo.BuscarDetalheAsync(id, ct);
        if (produto is null)
            return NotFound();

        if (User.FindFirstValue(ClaimTypes.NameIdentifier) is { } usuarioId)
            ViewData["MinhaNota"] = await avaliacoes.BuscarMinhaNotaAsync(id, usuarioId, ct);
        return View(produto);
    }

    [HttpPost("/produtos/{id:guid}/denuncia")]
    [EnableRateLimiting(LimitesRequisicao.Interacoes)]
    public async Task<IActionResult> Denunciar([FromRoute] Guid id, [FromForm] MotivoDenuncia? motivo,
        [FromServices] DenunciaService denuncias, CancellationToken ct)
    {
        var resultado = await denuncias.RegistrarAsync(id, UsuarioId, motivo, ct);
        TempData["Mensagem"] = resultado switch
        {
            ResultadoDenuncia.Registrada or ResultadoDenuncia.ProdutoSuspenso =>
                "Recebemos sua denúncia. Obrigado por ajudar a manter o Feito à Mão confiável.",
            ResultadoDenuncia.JaDenunciado => "Você já denunciou este produto. Obrigado!",
            ResultadoDenuncia.ProprioProduto => "Você não pode denunciar um produto do seu próprio ateliê.",
            ResultadoDenuncia.MotivoInvalido => "Escolha o motivo da denúncia.",
            _ => "Este produto não está mais disponível."
        };

        // Um produto suspenso ou indisponível deixa de abrir para o público: volta para a vitrine.
        return resultado is ResultadoDenuncia.ProdutoSuspenso or ResultadoDenuncia.NaoEncontrado
            ? RedirectToAction(nameof(HomeController.Index), "Home")
            : RedirectToAction(nameof(Detalhe), new { id });
    }

    [HttpPost("/produtos/{id:guid}/avaliacao")]
    [EnableRateLimiting(LimitesRequisicao.Interacoes)]
    public async Task<IActionResult> Avaliar([FromRoute] Guid id, [FromForm] int? nota,
        [FromServices] AvaliacaoService avaliacoes, CancellationToken ct)
    {
        var resultado = await avaliacoes.AvaliarAsync(id, UsuarioId, nota, ct);
        TempData["Mensagem"] = resultado switch
        {
            ResultadoAvaliacao.Registrada => "Obrigado! Sua avaliação foi registrada.",
            ResultadoAvaliacao.Atualizada => "Sua avaliação foi atualizada.",
            ResultadoAvaliacao.ProprioProduto => "Você não pode avaliar um produto do seu próprio ateliê.",
            ResultadoAvaliacao.NotaInvalida => "Escolha de 1 a 5 estrelas para avaliar.",
            _ => "Este produto não está mais disponível."
        };

        return resultado == ResultadoAvaliacao.NaoEncontrado
            ? RedirectToAction(nameof(HomeController.Index), "Home")
            : RedirectToAction(nameof(Detalhe), new { id });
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
    public async Task<IActionResult> Publicacao([FromRoute] Guid id, [FromForm] bool? publicado,
        [FromForm] string? versao, CancellationToken ct)
    {
        if (!ModelState.IsValid || publicado is null || !VersaoFormulario.Valida(versao))
            return BadRequest();

        return Finalizar(await catalogo.MudarPublicacaoAsync(id, UsuarioId, publicado.Value, versao!, ct),
            publicado.Value ? "Produto publicado." : "Produto pausado.");
    }

    [HttpGet("{id:guid}/excluir")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken ct)
    {
        var produto = await catalogo.BuscarEdicaoAsync(id, UsuarioId, ct);
        return produto is null ? NotFound() : View(produto);
    }

    [HttpPost("{id:guid}/excluir")]
    public async Task<IActionResult> ConfirmarExclusao([FromRoute] Guid id, [FromForm] string? versao, CancellationToken ct) =>
        VersaoFormulario.Valida(versao)
            ? Finalizar(await catalogo.ExcluirAsync(id, UsuarioId, versao!, ct), "Produto excluído.")
            : BadRequest();

    private async Task<IActionResult> SalvarAsync(Guid? id, FormularioProduto formulario, CancellationToken ct)
    {
        if (id.HasValue && !VersaoFormulario.Valida(formulario.Versao))
            return BadRequest();

        formulario.Id = id;
        if (id.HasValue)
        {
            var existente = await catalogo.BuscarEdicaoAsync(id.Value, UsuarioId, ct);
            if (existente is null)
                return NotFound();
            formulario.FotosAtuais = existente.Fotos;
        }

        var ordem = formulario.OrdemFotos?.Split(',', StringSplitOptions.RemoveEmptyEntries) ?? [];
        if (!ModelState.IsValid || formulario.PrecoValidado() is not decimal preco ||
            formulario.Categoria is not { } categoria || formulario.Disponibilidade is not { } disponibilidade)
            return ReexibirFormulario(formulario, ordem);

        if (formulario.Arquivos.Count > 5)
        {
            ModelState.AddModelError(nameof(formulario.Arquivos), "Envie até cinco fotos.");
            return ReexibirFormulario(formulario, ordem);
        }

        if (!ordem.Any(chave => chave.StartsWith("nova-", StringComparison.Ordinal)))
            ordem = ordem.Concat(Enumerable.Range(0, formulario.Arquivos.Count).Select(i => $"nova-{i}")).ToArray();

        try
        {
            var arquivos = formulario.Arquivos.Select<IFormFile, Func<Stream>>(file => file.OpenReadStream).ToArray();
            var dados = new DadosProduto(formulario.Nome, formulario.Descricao, categoria, preco,
                disponibilidade, formulario.Personalizavel);
            var resultado = await catalogo.SalvarAsync(id, UsuarioId,
                new SalvarProduto(dados, ordem.Select(InterpretarFoto).ToArray(), arquivos, formulario.Versao), ct);

            if (resultado == ResultadoProduto.DadosInvalidos)
                ModelState.AddModelError(string.Empty, "Confira os dados do produto.");
            else if (resultado == ResultadoProduto.FotosInvalidas)
                ModelState.AddModelError(nameof(formulario.Arquivos), "Selecione de uma a cinco fotos válidas.");
            else
                return Finalizar(resultado, id.HasValue ? "Produto atualizado." : "Produto publicado.");
        }
        catch (ImagemInvalidaException erro)
        {
            ModelState.AddModelError(nameof(formulario.Arquivos), erro.Message);
        }

        return ReexibirFormulario(formulario, ordem);
    }

    private ViewResult ReexibirFormulario(FormularioProduto formulario, IReadOnlyList<string> ordem)
    {
        if (ModelState.ContainsKey(nameof(FormularioProduto.OrdemFotos)))
        {
            var fotosSalvas = formulario.FotosAtuais.ToHashSet();
            formulario.FotosAtuais = ordem.Select(InterpretarFoto)
                .OfType<ReferenciaFoto.Existente>()
                .Select(foto => foto.Id)
                .Where(fotosSalvas.Contains)
                .Distinct()
                .ToArray();
        }

        return View("Formulario", formulario);
    }

    private static ReferenciaFoto InterpretarFoto(string chave)
    {
        if (Guid.TryParseExact(chave, "N", out var id))
            return new ReferenciaFoto.Existente(id);

        if (chave.StartsWith("nova-", StringComparison.Ordinal) &&
            int.TryParse(chave.AsSpan(5), out var indice) && chave == $"nova-{indice}")
            return new ReferenciaFoto.Nova(indice);

        return new ReferenciaFoto.Existente(Guid.Empty);
    }

    private IActionResult Finalizar(ResultadoProduto resultado, string mensagem)
    {
        if (resultado == ResultadoProduto.NaoEncontrado)
            return NotFound();

        TempData["LojaMensagem"] = resultado switch
        {
            ResultadoProduto.Sucesso => mensagem,
            ResultadoProduto.Suspenso =>
                "Este produto está suspenso por denúncias. Para reativá-lo, entre em contato com o suporte.",
            _ => "O produto foi alterado em outra sessão. Confira o estado atual antes de tentar novamente."
        };
        return RedirectToRoute("MeuEspaco");
    }
}
