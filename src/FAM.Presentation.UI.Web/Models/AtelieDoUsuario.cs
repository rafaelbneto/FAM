using System.Security.Claims;
using FAM.Application.Lojas;

namespace FAM.Presentation.UI.Web.Models;

/// <summary>Informa se o usuário logado já abriu um ateliê, consultando o banco uma vez por requisição.</summary>
public static class AtelieDoUsuario
{
    private const string Chave = "FAM.PossuiAtelie";

    public static async Task<bool> PossuiAtelieAsync(this HttpContext contexto)
    {
        if (contexto.Items.TryGetValue(Chave, out var valor) && valor is bool salvo)
            return salvo;

        var usuarioId = contexto.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var possui = usuarioId is not null && await contexto.RequestServices.GetRequiredService<LojaService>()
            .PossuiAtelieAsync(usuarioId, contexto.RequestAborted);
        contexto.Items[Chave] = possui;
        return possui;
    }
}
