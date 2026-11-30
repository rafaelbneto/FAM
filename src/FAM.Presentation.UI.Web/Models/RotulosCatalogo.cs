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
}
