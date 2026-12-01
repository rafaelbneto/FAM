using FAM.Application.Lojas;
using FAM.Application.Produtos;
using FAM.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FAM.Infra.Data.Persistence;

public sealed class CatalogoRepository(ApplicationDbContext contexto) : ICatalogoRepository
{
    private const string Comparacao = "Latin1_General_100_CI_AI";

    /// <summary>Produtos que o público pode ver: publicados pelo artesão e não suspensos por denúncias.</summary>
    internal static IQueryable<Produto> Visiveis(IQueryable<Produto> produtos) =>
        produtos.Where(produto => produto.Publicado && produto.SuspensoEm == null);

    private IQueryable<CardComVersao> ProjetarCards(IQueryable<Produto> produtos) =>
        produtos.Select(produto => new CardComVersao
        {
            Card = new CardProduto(produto.Id, produto.Nome, produto.Categoria, produto.Preco, produto.Disponibilidade,
                produto.Personalizavel, produto.Publicado, produto.Fotos.OrderBy(foto => foto.Ordem)
                    .Select(foto => (Guid?)foto.Id).FirstOrDefault(),
                produto.Loja.NomeFantasia, produto.Loja.Slug, produto.Loja.Endereco.Cidade, produto.Loja.Endereco.Uf,
                produto.LojaId, produto.Loja.FotoChave != null, produto.SuspensoEm != null,
                contexto.Avaliacoes.Where(avaliacao => avaliacao.ProdutoId == produto.Id)
                    .Average(avaliacao => (double?)avaliacao.Nota),
                contexto.Avaliacoes.Count(avaliacao => avaliacao.ProdutoId == produto.Id)),
            Versao = produto.Versao
        });

    private sealed class CardComVersao
    {
        public required CardProduto Card { get; init; }
        public required byte[] Versao { get; init; }
    }

    public async Task<Vitrine> BuscarVitrineAsync(FiltrosCatalogo filtros, CancellationToken ct)
    {
        var publicados = Visiveis(contexto.Produtos);
        var locais = await publicados.Select(produto => new { produto.Loja.Endereco.Cidade, produto.Loja.Endereco.Uf })
            .Distinct().OrderBy(local => local.Cidade).ThenBy(local => local.Uf)
            .Select(local => new LocalCatalogo(local.Cidade, local.Uf)).ToListAsync(ct);
        var consulta = publicados;
        if (!string.IsNullOrWhiteSpace(filtros.Busca))
            consulta = consulta.Where(produto =>
                EF.Functions.Collate(produto.Nome, Comparacao).Contains(filtros.Busca) ||
                EF.Functions.Collate(produto.Loja.NomeFantasia, Comparacao).Contains(filtros.Busca));
        if (filtros.Categoria is { } categoria)
            consulta = consulta.Where(produto => produto.Categoria == categoria);
        var selecionado = locais.FirstOrDefault(local => $"{local.Uf}/{local.Cidade}" == filtros.Local);
        if (selecionado is not null)
            consulta = consulta.Where(produto => produto.Loja.Endereco.Cidade == selecionado.Cidade &&
                produto.Loja.Endereco.Uf == selecionado.Uf);
        if (filtros.Personalizacao)
            consulta = consulta.Where(produto => produto.Personalizavel);
        if (filtros.Encomendas)
            consulta = consulta.Where(produto => produto.Loja.AceitaEncomendas);

        var total = await consulta.CountAsync(ct);
        var pagina = Math.Clamp(filtros.Pagina, 1, Math.Max(1, (total + FiltrosCatalogo.TamanhoPagina - 1) / FiltrosCatalogo.TamanhoPagina));
        var produtos = await ProjetarCards(consulta.OrderBy(produto => produto.Nome).ThenBy(produto => produto.Id)
            .Skip((pagina - 1) * FiltrosCatalogo.TamanhoPagina).Take(FiltrosCatalogo.TamanhoPagina))
            .Select(produto => produto.Card).ToListAsync(ct);
        return new(filtros with { Pagina = pagina, Local = selecionado is null ? null : filtros.Local }, produtos, locais, total);
    }

    public async Task<IReadOnlyList<CardProduto>> ListarPublicadosDoVendedorAsync(Guid lojaId, CancellationToken ct) =>
        await ProjetarCards(Visiveis(contexto.Produtos).Where(produto => produto.LojaId == lojaId)
            .OrderBy(produto => produto.Nome).ThenBy(produto => produto.Id))
            .Select(produto => produto.Card).ToListAsync(ct);

    public async Task<IReadOnlyList<ProdutoNoPainel>> ListarParaPainelAsync(Guid lojaId, CancellationToken ct)
    {
        var produtos = await ProjetarCards(contexto.Produtos.Where(produto => produto.LojaId == lojaId)
            .OrderBy(produto => produto.Nome).ThenBy(produto => produto.Id)).ToListAsync(ct);
        return produtos.Select(produto => new ProdutoNoPainel(produto.Card, Convert.ToBase64String(produto.Versao)))
            .ToArray();
    }

    public async Task<DetalheProduto?> BuscarDetalheAsync(Guid id, CancellationToken ct)
    {
        var detalhe = await (
            from produto in Visiveis(contexto.Produtos.AsSingleQuery())
            where produto.Id == id
            join perfil in LojaRepository.ProjetarPublicas(contexto.Lojas) on produto.LojaId equals perfil.Id
            select new
            {
                ProprietarioId = produto.Loja.UsuarioId,
                MediaAvaliacoes = contexto.Avaliacoes.Where(avaliacao => avaliacao.ProdutoId == produto.Id)
                    .Average(avaliacao => (double?)avaliacao.Nota),
                TotalAvaliacoes = contexto.Avaliacoes.Count(avaliacao => avaliacao.ProdutoId == produto.Id),
                produto.Id,
                produto.Nome,
                produto.Categoria,
                produto.Preco,
                produto.Disponibilidade,
                produto.Personalizavel,
                produto.Publicado,
                produto.Descricao,
                Fotos = produto.Fotos.OrderBy(foto => foto.Ordem).Select(foto => foto.Id).ToArray(),
                Vendedor = perfil
            }).SingleOrDefaultAsync(ct);
        if (detalhe is null)
            return null;

        var vendedor = detalhe.Vendedor;
        var card = new CardProduto(detalhe.Id, detalhe.Nome, detalhe.Categoria, detalhe.Preco,
            detalhe.Disponibilidade, detalhe.Personalizavel, detalhe.Publicado,
            detalhe.Fotos.Select(id => (Guid?)id).FirstOrDefault(),
            vendedor.NomeFantasia, vendedor.Slug, vendedor.Cidade, vendedor.Uf, vendedor.Id, vendedor.TemFoto,
            false, detalhe.MediaAvaliacoes, detalhe.TotalAvaliacoes);
        return new DetalheProduto(card, detalhe.Descricao, detalhe.Fotos, vendedor, detalhe.ProprietarioId);
    }

    public Task<Produto?> BuscarDoProprietarioAsync(Guid id, string usuarioId, CancellationToken ct) =>
        contexto.Produtos.Include(produto => produto.Fotos)
            .SingleOrDefaultAsync(produto => produto.Id == id && produto.Loja.UsuarioId == usuarioId, ct);

    public Task<Guid?> BuscarLojaIdAsync(string usuarioId, CancellationToken ct) =>
        contexto.Lojas.Where(loja => loja.UsuarioId == usuarioId).Select(loja => (Guid?)loja.Id).SingleOrDefaultAsync(ct);

    public Task<bool> PodeVerFotoAsync(Guid id, string? usuarioId, CancellationToken ct) =>
        contexto.Produtos.AnyAsync(produto =>
            ((produto.Publicado && produto.SuspensoEm == null) || produto.Loja.UsuarioId == usuarioId) &&
            produto.Fotos.Any(foto => foto.Id == id), ct);

    public void Adicionar(Produto produto) => contexto.Produtos.Add(produto);
    public void Remover(Produto produto) => contexto.Produtos.Remove(produto);

    public void MarcarEdicao(Produto produto, byte[] versao)
    {
        contexto.Entry(produto).Property(item => item.Versao).OriginalValue = versao;
        contexto.Entry(produto).Property(item => item.Nome).IsModified = true;
    }

    public async Task<bool> SalvarAsync(CancellationToken ct)
    {
        try
        {
            await contexto.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
