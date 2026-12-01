using FAM.Domain.Entities;

namespace FAM.Presentation.UI.Web.Models;

public static class RotulosCatalogo
{
    public static IReadOnlyList<CategoriaProduto> Categorias { get; } =
        Array.AsReadOnly(Enum.GetValues<CategoriaProduto>()
            .OrderBy(categoria => categoria == CategoriaProduto.Outros)
            .ToArray());

    public static string Rotulo(this CategoriaProduto categoria) => categoria switch
    {
        CategoriaProduto.Ceramica => "Cerâmica",
        CategoriaProduto.Croche => "Crochê",
        CategoriaProduto.Bordado => "Bordado",
        CategoriaProduto.Costura => "Costura",
        CategoriaProduto.Macrame => "Macramê",
        CategoriaProduto.Madeira => "Madeira",
        CategoriaProduto.Bijuterias => "Bijuterias",
        CategoriaProduto.VelasArtesanais => "Velas artesanais",
        CategoriaProduto.PapelariaArtesanal => "Papelaria artesanal",
        _ => "Outros"
    };

    public static string Rotulo(this DisponibilidadeProduto disponibilidade) =>
        disponibilidade == DisponibilidadeProduto.ProntaEntrega ? "Pronta entrega" : "Sob encomenda";

    public static IReadOnlyList<MotivoDenuncia> MotivosDenuncia { get; } = Enum.GetValues<MotivoDenuncia>();

    public static string Rotulo(this MotivoDenuncia motivo) => motivo switch
    {
        MotivoDenuncia.NaoArtesanal => "Não é artesanal ou é revenda",
        MotivoDenuncia.Golpe => "Golpe ou fraude",
        MotivoDenuncia.ConteudoImproprio => "Conteúdo impróprio ou ofensivo",
        MotivoDenuncia.InformacoesFalsas => "Informações falsas ou enganosas",
        _ => "Outro motivo"
    };

    /// <summary>Média com uma casa decimal, no formato brasileiro (ex.: 4,5).</summary>
    public static string FormatarMedia(double media) =>
        media.ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));

    public static string RotuloAvaliacoes(int total) => total == 1 ? "1 avaliação" : $"{total} avaliações";
}
