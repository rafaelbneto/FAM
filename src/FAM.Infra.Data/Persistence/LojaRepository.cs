using FAM.Application.Lojas;
using FAM.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FAM.Infra.Data.Persistence;

public sealed class LojaRepository(ApplicationDbContext contexto) : ILojaRepository
{
    public Task<Loja?> BuscarDoProprietarioAsync(string usuarioId, CancellationToken cancellationToken) =>
        contexto.Lojas.Include(loja => loja.Endereco)
            .SingleOrDefaultAsync(loja => loja.UsuarioId == usuarioId, cancellationToken);

    public Task<bool> ExisteDoProprietarioAsync(string usuarioId, CancellationToken cancellationToken) =>
        contexto.Lojas.AnyAsync(loja => loja.UsuarioId == usuarioId, cancellationToken);

    internal static IQueryable<LojaPublica> ProjetarPublicas(IQueryable<Loja> lojas) =>
        lojas.Select(loja => new LojaPublica
        {
            Id = loja.Id,
            NomeFantasia = loja.NomeFantasia,
            Apresentacao = loja.Apresentacao,
            Cidade = loja.Endereco.Cidade,
            Uf = loja.Endereco.Uf,
            Slug = loja.Slug,
            WhatsApp = loja.ExibirWhatsApp ? loja.WhatsApp : null,
            Instagram = loja.ExibirInstagram ? loja.Instagram : null,
            EmailPublico = loja.ExibirEmail ? loja.EmailPublico : null,
            Pinterest = loja.ExibirPinterest ? loja.Pinterest : null,
            TemFoto = loja.FotoChave != null,
            AceitaEncomendas = loja.AceitaEncomendas
        });

    public Task<LojaPublica?> BuscarPublicaAsync(string slug, CancellationToken cancellationToken) =>
        ProjetarPublicas(contexto.Lojas.Where(loja => loja.Slug == slug))
            .SingleOrDefaultAsync(cancellationToken);

    public void Adicionar(Loja loja) => contexto.Lojas.Add(loja);

    public Task<string?> BuscarChaveFotoAsync(Guid id, CancellationToken ct) =>
        contexto.Lojas.Where(loja => loja.Id == id).Select(loja => loja.FotoChave).SingleOrDefaultAsync(ct);

    public void MarcarEdicao(Loja loja) => contexto.Entry(loja).Property(item => item.NomeFantasia).IsModified = true;

    public async Task<IReadOnlyList<Guid>?> RemoverAsync(Loja loja, CancellationToken ct)
    {
        await using var transacao = await contexto.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var fotos = await contexto.Produtos.Where(produto => produto.LojaId == loja.Id)
            .SelectMany(produto => produto.Fotos).Select(foto => foto.Id).ToListAsync(ct);
        if (Guid.TryParseExact(loja.FotoChave, "N", out var fotoPerfil))
            fotos.Add(fotoPerfil);

        contexto.Lojas.Remove(loja);
        ct.ThrowIfCancellationRequested();
        if (await SalvarAsync(CancellationToken.None) != ResultadoLoja.Sucesso)
            return null;

        await transacao.CommitAsync(CancellationToken.None);
        return fotos;
    }

    public async Task<ResultadoLoja> SalvarAsync(CancellationToken cancellationToken)
    {
        try
        {
            await contexto.SaveChangesAsync(cancellationToken);
            return ResultadoLoja.Sucesso;
        }
        catch (DbUpdateConcurrencyException)
        {
            return ResultadoLoja.AlteracaoConcorrente;
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 } sql)
        {
            if (sql.Message.Contains("'IX_Loja_UsuarioId'", StringComparison.Ordinal))
                return ResultadoLoja.LojaExistente;

            if (sql.Message.Contains("'IX_Loja_Slug'", StringComparison.Ordinal))
                return ResultadoLoja.SlugEmUso;

            throw;
        }
    }
}
