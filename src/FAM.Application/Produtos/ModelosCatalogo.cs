using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using FAM.Application.Lojas;
using FAM.Domain.Entities;

namespace FAM.Application.Produtos;

public class DadosProduto : IValidatableObject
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
}

public static class RotulosCatalogo
{
    public static string Rotulo(this CategoriaProduto categoria) => categoria switch
    {
        CategoriaProduto.Ceramica => "Cerâmica",
        CategoriaProduto.Croche => "Crochê",
        CategoriaProduto.Bordado => "Bordado",
        CategoriaProduto.Costura => "Costura",
        _ => "Outros"
    };

    public static string Rotulo(this DisponibilidadeProduto disponibilidade) =>
        disponibilidade == DisponibilidadeProduto.ProntaEntrega ? "Pronta entrega" : "Sob encomenda";
}

public sealed record LocalCatalogo(string Cidade, string Uf);
public sealed record FiltrosCatalogo(string? Busca, CategoriaProduto? Categoria, string? Local, bool Personalizacao,
    int Pagina = 1)
{
    public const int TamanhoPagina = 24;
}
public sealed record CardProduto(Guid Id, string Nome, CategoriaProduto Categoria, decimal Preco,
    DisponibilidadeProduto Disponibilidade, bool Personalizavel, bool Publicado, Guid? FotoId,
    string Vendedor, string Slug, string Cidade, string Uf, Guid LojaId, bool VendedorTemFoto);
public sealed record DetalheProduto(CardProduto Produto, string Descricao, IReadOnlyList<Guid> Fotos, LojaPublica Vendedor);
public sealed record Vitrine(FiltrosCatalogo Filtros, IReadOnlyList<CardProduto> Produtos,
    IReadOnlyList<LocalCatalogo> Locais, int Total);
public sealed record ProdutoEmEdicao(Guid Id, DadosProduto Dados, IReadOnlyList<Guid> Fotos, string Versao);
