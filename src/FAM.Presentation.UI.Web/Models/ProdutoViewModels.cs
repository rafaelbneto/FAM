using FAM.Application.Lojas;
using FAM.Application.Produtos;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FAM.Presentation.UI.Web.Models;

public sealed class FormularioProduto : DadosProduto
{
    public string? Versao { get; set; }
    public List<IFormFile> Arquivos { get; set; } = [];
    public string? OrdemFotos { get; set; }
    [BindNever]
    public IReadOnlyList<Guid> FotosAtuais { get; set; } = [];
    [BindNever]
    public Guid? Id { get; set; }

    public static FormularioProduto DaEdicao(ProdutoEmEdicao produto) => new()
    {
        Id = produto.Id,
        Versao = produto.Versao,
        FotosAtuais = produto.Fotos,
        Nome = produto.Dados.Nome,
        Descricao = produto.Dados.Descricao,
        Categoria = produto.Dados.Categoria,
        Preco = produto.Dados.Preco,
        Disponibilidade = produto.Dados.Disponibilidade,
        Personalizavel = produto.Dados.Personalizavel
    };
}

public sealed record PainelVendedor(LojaPrivada? Loja, IReadOnlyList<CardProduto> Produtos);
public sealed record PerfilVendedor(LojaPublica Loja, IReadOnlyList<CardProduto> Produtos);
public sealed record ContatosVendedor(LojaPublica Loja, string? Produto = null);
