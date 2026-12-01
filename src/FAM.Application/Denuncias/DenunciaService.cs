using FAM.Domain.Entities;

namespace FAM.Application.Denuncias;

/// <summary>Dados mínimos de um produto visível na vitrine, usados por denúncias e avaliações.</summary>
public sealed record ProdutoVisivel(Guid Id, string ProprietarioId, DateTime? ReativadoEm);

public interface IDenunciaRepository
{
    Task<ProdutoVisivel?> BuscarProdutoVisivelAsync(Guid produtoId, CancellationToken ct);

    /// <summary>Grava a denúncia. Retorna falso quando a conta já denunciou o produto.</summary>
    Task<bool> AdicionarAsync(Denuncia denuncia, CancellationToken ct);

    Task<IReadOnlyList<DateTime>> ListarDatasAsync(Guid produtoId, DateTime desde, CancellationToken ct);

    /// <summary>Suspende o produto se ele ainda não estiver suspenso.</summary>
    Task SuspenderAsync(Guid produtoId, DateTime agora, CancellationToken ct);
}

public enum ResultadoDenuncia { Registrada, ProdutoSuspenso, JaDenunciado, ProprioProduto, MotivoInvalido, NaoEncontrado }

public sealed class DenunciaService(IDenunciaRepository repositorio, TimeProvider relogio)
{
    public async Task<ResultadoDenuncia> RegistrarAsync(Guid produtoId, string usuarioId, MotivoDenuncia? motivo,
        CancellationToken ct)
    {
        if (motivo is not { } motivoEscolhido || !Enum.IsDefined(motivoEscolhido))
            return ResultadoDenuncia.MotivoInvalido;

        var produto = await repositorio.BuscarProdutoVisivelAsync(produtoId, ct);
        if (produto is null)
            return ResultadoDenuncia.NaoEncontrado;
        if (produto.ProprietarioId == usuarioId)
            return ResultadoDenuncia.ProprioProduto;

        var agora = relogio.GetUtcNow().UtcDateTime;
        if (!await repositorio.AdicionarAsync(new Denuncia(produto.Id, usuarioId, motivoEscolhido, agora), ct))
            return ResultadoDenuncia.JaDenunciado;

        var desde = agora - RegrasSuspensao.MaiorJanela;
        if (produto.ReativadoEm > desde)
            desde = produto.ReativadoEm.Value;

        var datas = await repositorio.ListarDatasAsync(produto.Id, desde, ct);
        if (!RegrasSuspensao.DeveSuspender(datas, agora, produto.ReativadoEm))
            return ResultadoDenuncia.Registrada;

        await repositorio.SuspenderAsync(produto.Id, agora, CancellationToken.None);
        return ResultadoDenuncia.ProdutoSuspenso;
    }
}
