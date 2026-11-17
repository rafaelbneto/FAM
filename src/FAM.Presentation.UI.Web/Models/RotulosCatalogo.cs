using FAM.Domain.Entities;

namespace FAM.Presentation.UI.Web.Models;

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
