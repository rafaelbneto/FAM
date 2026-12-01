using FAM.Application.Denuncias;
using FAM.Domain.Entities;

namespace FAM.Application.Avaliacoes;

public interface IAvaliacaoRepository
{
    Task<ProdutoVisivel?> BuscarProdutoVisivelAsync(Guid produtoId, CancellationToken ct);
    Task<Avaliacao?> BuscarAsync(Guid produtoId, string usuarioId, CancellationToken ct);
    void Adicionar(Avaliacao avaliacao);

    /// <summary>Grava as alterações. Retorna falso quando outra requisição já criou a avaliação da mesma conta.</summary>
    Task<bool> SalvarAsync(CancellationToken ct);
}

public enum ResultadoAvaliacao { Registrada, Atualizada, ProprioProduto, NotaInvalida, NaoEncontrado }

public sealed class AvaliacaoService(IAvaliacaoRepository repositorio, TimeProvider relogio)
{
    public async Task<int?> BuscarMinhaNotaAsync(Guid produtoId, string usuarioId, CancellationToken ct) =>
        (await repositorio.BuscarAsync(produtoId, usuarioId, ct))?.Nota;

    public async Task<ResultadoAvaliacao> AvaliarAsync(Guid produtoId, string usuarioId, int? nota, CancellationToken ct)
    {
        if (nota is not { } valor || !Avaliacao.NotaValida(valor))
            return ResultadoAvaliacao.NotaInvalida;

        var produto = await repositorio.BuscarProdutoVisivelAsync(produtoId, ct);
        if (produto is null)
            return ResultadoAvaliacao.NaoEncontrado;
        if (produto.ProprietarioId == usuarioId)
            return ResultadoAvaliacao.ProprioProduto;

        var agora = relogio.GetUtcNow().UtcDateTime;
        if (await AtualizarExistenteAsync(produtoId, usuarioId, valor, agora, ct))
            return ResultadoAvaliacao.Atualizada;

        repositorio.Adicionar(new Avaliacao(produtoId, usuarioId, valor, agora));
        if (await repositorio.SalvarAsync(ct))
            return ResultadoAvaliacao.Registrada;

        // Outra requisição da mesma conta criou a avaliação ao mesmo tempo: aplica a nota sobre ela.
        return await AtualizarExistenteAsync(produtoId, usuarioId, valor, agora, ct)
            ? ResultadoAvaliacao.Atualizada
            : ResultadoAvaliacao.NaoEncontrado;
    }

    private async Task<bool> AtualizarExistenteAsync(Guid produtoId, string usuarioId, int nota, DateTime agora,
        CancellationToken ct)
    {
        var existente = await repositorio.BuscarAsync(produtoId, usuarioId, ct);
        if (existente is null)
            return false;

        existente.AlterarNota(nota, agora);
        return await repositorio.SalvarAsync(ct);
    }
}
