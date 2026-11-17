using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using FAM.Domain.Entities;
using FAM.Application.Imagens;

namespace FAM.Application.Lojas;

public sealed class LojaService(ILojaRepository lojas, IArquivoImagens imagens)
{
    public async Task<LojaPrivada?> BuscarMinhaLojaAsync(string usuarioId, CancellationToken cancellationToken)
    {
        var loja = await lojas.BuscarDoProprietarioAsync(usuarioId, cancellationToken);
        return loja is null ? null : new LojaPrivada(loja.Id, loja.Slug, PerfilLoja.DaLoja(loja), loja.FotoChave != null);
    }

    public Task<LojaPublica?> BuscarPublicaAsync(string slug, CancellationToken cancellationToken) =>
        lojas.BuscarPublicaAsync(slug, cancellationToken);

    public async Task<Stream?> AbrirFotoAsync(Guid id, CancellationToken ct)
    {
        var chave = await lojas.BuscarChaveFotoAsync(id, ct);
        return Guid.TryParseExact(chave, "N", out var arquivo) ? imagens.Abrir(arquivo) : null;
    }

    public async Task<ResultadoLoja> CriarAsync(string usuarioId, PerfilLoja perfil, Stream? foto, CancellationToken cancellationToken)
    {
        if (await lojas.BuscarDoProprietarioAsync(usuarioId, cancellationToken) is not null)
            return ResultadoLoja.LojaExistente;

        var slug = GerarSlug(perfil.NomeFantasia);
        var endereco = new Endereco(perfil.Cep, perfil.Logradouro, perfil.Numero, perfil.Bairro,
            perfil.Cidade, perfil.Uf, Opcional(perfil.Complemento));
        var loja = new Loja(usuarioId, perfil.NomeFantasia, slug, endereco);
        lojas.Adicionar(loja);

        return await SalvarPerfilAsync(loja, perfil, slug, foto, false, cancellationToken);
    }

    public async Task<ResultadoLoja> EditarAsync(string usuarioId, Guid id, PerfilLoja perfil, Stream? foto, bool removerFoto,
        CancellationToken cancellationToken)
    {
        var loja = await lojas.BuscarDoProprietarioAsync(usuarioId, cancellationToken);
        if (loja is null || loja.Id != id)
            return ResultadoLoja.NaoEncontrada;

        if (Convert.ToBase64String(loja.Versao) != perfil.Versao)
            return ResultadoLoja.AlteracaoConcorrente;
        lojas.MarcarEdicao(loja);

        var slug = loja.Slug;
        if (!string.Equals(loja.NomeFantasia, perfil.NomeFantasia.Trim(), StringComparison.Ordinal))
        {
            slug = GerarSlug(perfil.NomeFantasia);
            if (string.Equals(slug, loja.Slug, StringComparison.OrdinalIgnoreCase))
                slug = ComSufixo(slug);
        }

        loja.Endereco.Atualizar(perfil.Cep, perfil.Logradouro, perfil.Numero, perfil.Bairro, perfil.Cidade,
            perfil.Uf, Opcional(perfil.Complemento));
        return await SalvarPerfilAsync(loja, perfil, slug, foto, removerFoto, cancellationToken);
    }

    public async Task<ResultadoLoja> ExcluirAsync(string usuarioId, Guid id, CancellationToken cancellationToken)
    {
        var loja = await lojas.BuscarDoProprietarioAsync(usuarioId, cancellationToken);
        if (loja is null || loja.Id != id)
            return ResultadoLoja.NaoEncontrada;

        var fotos = await lojas.RemoverAsync(loja, cancellationToken);
        if (fotos is null)
            return ResultadoLoja.AlteracaoConcorrente;
        foreach (var foto in fotos)
            imagens.Excluir(foto);
        return ResultadoLoja.Sucesso;
    }

    private async Task<ResultadoLoja> SalvarPerfilAsync(Loja loja, PerfilLoja perfil, string slug, Stream? foto,
        bool removerFoto,
        CancellationToken cancellationToken)
    {
        var fotoAnterior = loja.FotoChave;
        Guid? novaFoto = null;
        var confirmado = false;
        try
        {
            if (foto is not null)
            {
                novaFoto = await imagens.SalvarAsync(foto, cancellationToken);
                loja.DefinirFoto(novaFoto.Value.ToString("N"));
            }
            else if (removerFoto)
            {
                loja.DefinirFoto(null);
            }

            AtualizarPerfil(loja, perfil, slug);
            cancellationToken.ThrowIfCancellationRequested();
            var resultado = await lojas.SalvarAsync(CancellationToken.None);
            if (resultado == ResultadoLoja.SlugEmUso)
            {
                AtualizarPerfil(loja, perfil, ComSufixo(slug));
                resultado = await lojas.SalvarAsync(CancellationToken.None);
            }

            confirmado = resultado == ResultadoLoja.Sucesso;
            if (confirmado && (novaFoto.HasValue || removerFoto) && Guid.TryParseExact(fotoAnterior, "N", out var anterior))
                imagens.Excluir(anterior);
            return resultado;
        }
        finally
        {
            if (!confirmado && novaFoto.HasValue)
                imagens.Excluir(novaFoto.Value);
        }
    }

    private static void AtualizarPerfil(Loja loja, PerfilLoja perfil, string slug)
    {
        loja.AtualizarPerfil(perfil.NomeFantasia, slug, Opcional(perfil.Apresentacao), perfil.WhatsAppNormalizado(),
            Opcional(perfil.Instagram)?.TrimStart('@'), Opcional(perfil.EmailPublico));
        loja.AtualizarDivulgacao(Opcional(perfil.Pinterest)?.TrimStart('@'), perfil.AceitaEncomendas,
            perfil.ExibirWhatsApp, perfil.ExibirInstagram, perfil.ExibirEmail, perfil.ExibirPinterest);
    }

    private static string? Opcional(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    private static string GerarSlug(string nome)
    {
        var normalizado = nome.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var semAcentos = string.Concat(normalizado.Where(c =>
            CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));
        var slug = Regex.Replace(semAcentos, "[^a-z0-9]+", "-").Trim('-');
        return slug.Length == 0 ? "loja" : slug;
    }

    private static string ComSufixo(string slug) =>
        $"{slug[..Math.Min(slug.Length, 117)].TrimEnd('-')}-{Guid.NewGuid():N}";
}
