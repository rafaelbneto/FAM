namespace FAM.Presentation.UI.Web.Models;

internal static class VersaoFormulario
{
    public static bool Valida(string? versao)
    {
        Span<byte> bytes = stackalloc byte[8];
        return versao is not null && Convert.TryFromBase64String(versao, bytes, out var tamanho) &&
            tamanho == bytes.Length && Convert.ToBase64String(bytes) == versao;
    }
}
