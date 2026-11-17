using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using FAM.Domain.Entities;
using FAM.Application.Lojas;
using FAM.Application.Produtos;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FAM.Presentation.UI.Web.Models;

public sealed class FormularioProduto : IValidatableObject
{
    [Required(ErrorMessage = "Informe o nome."), StringLength(150)]
    public string Nome { get; set; } = "";

    [Required(ErrorMessage = "Informe a descrição."), StringLength(3000), Display(Name = "Descrição")]
    public string Descricao { get; set; } = "";

    [Required, EnumDataType(typeof(CategoriaProduto))]
    public CategoriaProduto? Categoria { get; set; }

    [Required, Display(Name = "Preço (R$)")]
    public string Preco { get; set; } = "";

    [Required, EnumDataType(typeof(DisponibilidadeProduto))]
    public DisponibilidadeProduto? Disponibilidade { get; set; }

    public bool Personalizavel { get; set; }

    public decimal? PrecoValidado()
    {
        var valor = Preco?.Trim() ?? "";
        return Regex.IsMatch(valor, @"\A[0-9]{1,6}([,.][0-9]{1,2})?\z") &&
            decimal.TryParse(valor.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture,
                out var preco) && preco >= 0.01m
            ? preco : null;
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (PrecoValidado() is null)
            yield return new ValidationResult("Informe um preço entre R$ 0,01 e R$ 999.999,99, com até duas casas decimais e sem separador de milhar.", [nameof(Preco)]);
    }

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
        Preco = produto.Dados.Preco.ToString("0.00", CultureInfo.GetCultureInfo("pt-BR")),
        Disponibilidade = produto.Dados.Disponibilidade,
        Personalizavel = produto.Dados.Personalizavel
    };
}

public sealed record PainelVendedor(LojaPrivada? Loja, IReadOnlyList<ProdutoNoPainel> Produtos);
public sealed record PerfilVendedor(LojaPublica Loja, IReadOnlyList<CardProduto> Produtos);
public sealed record ContatosVendedor(LojaPublica Loja, string? Produto = null);
