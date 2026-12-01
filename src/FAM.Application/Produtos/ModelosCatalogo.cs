using FAM.Application.Lojas;
using FAM.Domain.Entities;

namespace FAM.Application.Produtos;

public sealed record DadosProduto(string Nome, string Descricao, CategoriaProduto Categoria, decimal Preco,
    DisponibilidadeProduto Disponibilidade, bool Personalizavel);

public abstract record ReferenciaFoto
{
    public sealed record Existente(Guid Id) : ReferenciaFoto;
    public sealed record Nova(int Indice) : ReferenciaFoto;
}

public sealed record SalvarProduto(DadosProduto Dados, IReadOnlyList<ReferenciaFoto> OrdemFotos,
    IReadOnlyList<Func<Stream>> NovasFotos, string? Versao);

public sealed record LocalCatalogo(string Cidade, string Uf);
public sealed record FiltrosCatalogo(string? Busca, CategoriaProduto? Categoria, string? Local, bool Personalizacao,
    bool Encomendas = false, int Pagina = 1)
{
    public const int TamanhoPagina = 24;
}
public sealed record CardProduto(Guid Id, string Nome, CategoriaProduto Categoria, decimal Preco,
    DisponibilidadeProduto Disponibilidade, bool Personalizavel, bool Publicado, Guid? FotoId,
    string Vendedor, string Slug, string Cidade, string Uf, Guid LojaId, bool VendedorTemFoto,
    bool Suspenso, double? MediaAvaliacoes, int TotalAvaliacoes);
public sealed record DetalheProduto(CardProduto Produto, string Descricao, IReadOnlyList<Guid> Fotos, LojaPublica Vendedor,
    string ProprietarioId);
public sealed record Vitrine(FiltrosCatalogo Filtros, IReadOnlyList<CardProduto> Produtos,
    IReadOnlyList<LocalCatalogo> Locais, int Total);
public sealed record ProdutoEmEdicao(Guid Id, DadosProduto Dados, IReadOnlyList<Guid> Fotos, string Versao);

public sealed record ProdutoNoPainel(CardProduto Card, string Versao);
