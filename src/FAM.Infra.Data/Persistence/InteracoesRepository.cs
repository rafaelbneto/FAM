using FAM.Application.Avaliacoes;
using FAM.Application.Denuncias;
using FAM.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FAM.Infra.Data.Persistence;

internal static class ConsultasInteracao
{
    public static Task<ProdutoVisivel?> BuscarProdutoVisivelAsync(ApplicationDbContext contexto, Guid produtoId,
        CancellationToken ct) =>
        CatalogoRepository.Visiveis(contexto.Produtos)
            .Where(produto => produto.Id == produtoId)
            .Select(produto => new ProdutoVisivel(produto.Id, produto.Loja.UsuarioId, produto.ReativadoEm))
            .SingleOrDefaultAsync(ct);

    public static bool ViolouIndiceUnico(DbUpdateException erro) =>
        erro.InnerException is SqlException { Number: 2601 or 2627 };

    public static void DescartarInclusoes<T>(ApplicationDbContext contexto) where T : class
    {
        foreach (var entrada in contexto.ChangeTracker.Entries<T>().Where(item => item.State == EntityState.Added).ToArray())
            entrada.State = EntityState.Detached;
    }
}

public sealed class DenunciaRepository(ApplicationDbContext contexto) : IDenunciaRepository
{
    public Task<ProdutoVisivel?> BuscarProdutoVisivelAsync(Guid produtoId, CancellationToken ct) =>
        ConsultasInteracao.BuscarProdutoVisivelAsync(contexto, produtoId, ct);

    public async Task<bool> AdicionarAsync(Denuncia denuncia, CancellationToken ct)
    {
        contexto.Denuncias.Add(denuncia);
        try
        {
            await contexto.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException erro) when (ConsultasInteracao.ViolouIndiceUnico(erro))
        {
            ConsultasInteracao.DescartarInclusoes<Denuncia>(contexto);
            return false;
        }
    }

    public async Task<IReadOnlyList<DateTime>> ListarDatasAsync(Guid produtoId, DateTime desde, CancellationToken ct) =>
        await contexto.Denuncias
            .Where(denuncia => denuncia.ProdutoId == produtoId && denuncia.CriadaEm > desde)
            .Select(denuncia => denuncia.CriadaEm)
            .ToListAsync(ct);

    public Task SuspenderAsync(Guid produtoId, DateTime agora, CancellationToken ct) =>
        contexto.Produtos
            .Where(produto => produto.Id == produtoId && produto.SuspensoEm == null)
            .ExecuteUpdateAsync(alteracao => alteracao.SetProperty(produto => produto.SuspensoEm, agora), ct);
}

public sealed class AvaliacaoRepository(ApplicationDbContext contexto) : IAvaliacaoRepository
{
    public Task<ProdutoVisivel?> BuscarProdutoVisivelAsync(Guid produtoId, CancellationToken ct) =>
        ConsultasInteracao.BuscarProdutoVisivelAsync(contexto, produtoId, ct);

    public Task<Avaliacao?> BuscarAsync(Guid produtoId, string usuarioId, CancellationToken ct) =>
        contexto.Avaliacoes.SingleOrDefaultAsync(
            avaliacao => avaliacao.ProdutoId == produtoId && avaliacao.UsuarioId == usuarioId, ct);

    public void Adicionar(Avaliacao avaliacao) => contexto.Avaliacoes.Add(avaliacao);

    public async Task<bool> SalvarAsync(CancellationToken ct)
    {
        try
        {
            await contexto.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException erro) when (ConsultasInteracao.ViolouIndiceUnico(erro))
        {
            ConsultasInteracao.DescartarInclusoes<Avaliacao>(contexto);
            return false;
        }
    }
}
