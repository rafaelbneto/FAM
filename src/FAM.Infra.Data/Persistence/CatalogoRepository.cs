using System.Linq.Expressions;
using FAM.Application.Lojas;
using FAM.Application.Produtos;
using FAM.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FAM.Infra.Data.Persistence;

public sealed class CatalogoRepository(ApplicationDbContext contexto) : ICatalogoRepository
{
    private const string Comparacao = "Latin1_General_100_CI_AI";

    private static readonly Expression<Func<Produto, CardProduto>> ProjetarCard = produto =>
        new CardProduto(produto.Id, produto.Nome, produto.Categoria, produto.Preco, produto.Disponibilidade,
            produto.Personalizavel, produto.Publicado, produto.Fotos.OrderBy(foto => foto.Ordem)
                .Select(foto => (Guid?)foto.Id).FirstOrDefault(),
            produto.Loja.NomeFantasia, produto.Loja.Slug, produto.Loja.Endereco.Cidade, produto.Loja.Endereco.Uf,
            produto.LojaId, produto.Loja.FotoChave != null);

    public async Task<Vitrine> BuscarVitrineAsync(FiltrosCatalogo filtros, CancellationToken ct)
    {
        var publicados = contexto.Produtos.Where(produto => produto.Publicado);
        var locais = await publicados.Select(produto => new { produto.Loja.Endereco.Cidade, produto.Loja.Endereco.Uf })
            .Distinct().OrderBy(local => local.Cidade).ThenBy(local => local.Uf)
            .Select(local => new LocalCatalogo(local.Cidade, local.Uf)).ToListAsync(ct);
        var consulta = publicados;
        if (!string.IsNullOrWhiteSpace(filtros.Busca))
            consulta = consulta.Where(produto => EF.Functions.Collate(produto.Nome, Comparacao).Contains(filtros.Busca));
        if (filtros.Categoria is { } categoria)
            consulta = consulta.Where(produto => produto.Categoria == categoria);
        var selecionado = locais.FirstOrDefault(local => $"{local.Uf}/{local.Cidade}" == filtros.Local);
        if (selecionado is not null)
            consulta = consulta.Where(produto => produto.Loja.Endereco.Cidade == selecionado.Cidade &&
                produto.Loja.Endereco.Uf == selecionado.Uf);
        if (filtros.Personalizacao)
            consulta = consulta.Where(produto => produto.Personalizavel);

        var total = await consulta.CountAsync(ct);
        var pagina = Math.Clamp(filtros.Pagina, 1, Math.Max(1, (total + FiltrosCatalogo.TamanhoPagina - 1) / FiltrosCatalogo.TamanhoPagina));
        var produtos = await consulta.OrderBy(produto => produto.Nome).ThenBy(produto => produto.Id)
            .Skip((pagina - 1) * FiltrosCatalogo.TamanhoPagina).Take(FiltrosCatalogo.TamanhoPagina)
            .Select(ProjetarCard).ToListAsync(ct);
        return new(filtros with { Pagina = pagina, Local = selecionado is null ? null : filtros.Local }, produtos, locais, total);
    }

    public async Task<IReadOnlyList<CardProduto>> ListarDoVendedorAsync(Guid lojaId, bool somentePublicados, CancellationToken ct) =>
        await contexto.Produtos.Where(produto => produto.LojaId == lojaId && (!somentePublicados || produto.Publicado))
            .OrderBy(produto => produto.Nome).ThenBy(produto => produto.Id).Select(ProjetarCard).ToListAsync(ct);

    public async Task<DetalheProduto?> BuscarDetalheAsync(Guid id, CancellationToken ct)
    {
        var consulta = contexto.Produtos.Where(produto => produto.Id == id && produto.Publicado);
        var card = await consulta.Select(ProjetarCard).SingleOrDefaultAsync(ct);
        if (card is null)
            return null;

        var detalhe = await consulta.Select(produto => new
        {
            produto.Descricao,
            Fotos = produto.Fotos.OrderBy(foto => foto.Ordem).Select(foto => foto.Id).ToArray(),
            Vendedor = new LojaPublica(produto.Loja.Id, produto.Loja.NomeFantasia, produto.Loja.Apresentacao,
                produto.Loja.Endereco.Cidade, produto.Loja.Endereco.Uf,
                produto.Loja.ExibirWhatsApp ? produto.Loja.WhatsApp : null,
                produto.Loja.ExibirInstagram ? produto.Loja.Instagram : null,
                produto.Loja.ExibirEmail ? produto.Loja.EmailPublico : null,
                produto.Loja.ExibirPinterest ? produto.Loja.Pinterest : null,
                produto.Loja.FotoChave != null, produto.Loja.AceitaEncomendas)
        }).SingleOrDefaultAsync(ct);
        return detalhe is null ? null : new DetalheProduto(card with { FotoId = detalhe.Fotos.FirstOrDefault() },
            detalhe.Descricao, detalhe.Fotos, detalhe.Vendedor);
    }

    public Task<Produto?> BuscarDoProprietarioAsync(Guid id, string usuarioId, CancellationToken ct) =>
        contexto.Produtos.Include(produto => produto.Fotos)
            .SingleOrDefaultAsync(produto => produto.Id == id && produto.Loja.UsuarioId == usuarioId, ct);

    public Task<Guid?> BuscarLojaIdAsync(string usuarioId, CancellationToken ct) =>
        contexto.Lojas.Where(loja => loja.UsuarioId == usuarioId).Select(loja => (Guid?)loja.Id).SingleOrDefaultAsync(ct);

    public Task<bool> PodeVerFotoAsync(Guid id, string? usuarioId, CancellationToken ct) =>
        contexto.Produtos.AnyAsync(produto => (produto.Publicado || produto.Loja.UsuarioId == usuarioId) &&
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
