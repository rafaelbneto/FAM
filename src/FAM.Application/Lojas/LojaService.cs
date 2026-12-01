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
        return loja is null ? null : new LojaPrivada(loja.Id, loja.Slug, PerfilLoja.DaLoja(loja), loja.FotoChave != null, Convert.ToBase64String(loja.Versao));
    }

    public Task<bool> PossuiAtelieAsync(string usuarioId, CancellationToken cancellationToken) =>
        lojas.ExisteDoProprietarioAsync(usuarioId, cancellationToken);

    public Task<LojaPublica?> BuscarPublicaAsync(string slug, CancellationToken cancellationToken) =>
        lojas.BuscarPublicaAsync(slug, cancellationToken);

    public async Task<Stream?> AbrirFotoAsync(Guid id, CancellationToken ct)
    {
        var chave = await lojas.BuscarChaveFotoAsync(id, ct);
        return Guid.TryParseExact(chave, "N", out var arquivo) ? imagens.Abrir(arquivo) : null;
    }

    public async Task<ResultadoLoja> CriarAsync(string usuarioId, SalvarPerfil comando, CancellationToken cancellationToken)
    {
        if (await lojas.BuscarDoProprietarioAsync(usuarioId, cancellationToken) is not null)
            return ResultadoLoja.LojaExistente;

        var perfil = comando.Perfil;
        if (!PerfilValido(perfil))
            return ResultadoLoja.DadosInvalidos;

        var slug = GerarSlug(perfil.NomeFantasia);
        var endereco = new Endereco(perfil.Cep, perfil.Logradouro, perfil.Numero, perfil.Bairro,
            perfil.Cidade, perfil.Uf, Opcional(perfil.Complemento));
        var loja = new Loja(usuarioId, slug, endereco);

        return await SalvarPerfilAsync(loja, comando with { RemoverFoto = false }, criando: true, cancellationToken);
    }

    public async Task<ResultadoLoja> EditarAsync(string usuarioId, Guid id, SalvarPerfil comando,
        CancellationToken cancellationToken)
    {
        var loja = await lojas.BuscarDoProprietarioAsync(usuarioId, cancellationToken);
        if (loja is null || loja.Id != id)
            return ResultadoLoja.NaoEncontrada;

        if (Convert.ToBase64String(loja.Versao) != comando.Versao)
            return ResultadoLoja.AlteracaoConcorrente;
        var perfil = comando.Perfil;
        if (!PerfilValido(perfil))
            return ResultadoLoja.DadosInvalidos;

        loja.Endereco.Atualizar(perfil.Cep, perfil.Logradouro, perfil.Numero, perfil.Bairro, perfil.Cidade,
            perfil.Uf, Opcional(perfil.Complemento));
        return await SalvarPerfilAsync(loja, comando, criando: false, cancellationToken);
    }

    public async Task<ResultadoLoja> ExcluirAsync(string usuarioId, Guid id, string versao, CancellationToken cancellationToken)
    {
        var loja = await lojas.BuscarDoProprietarioAsync(usuarioId, cancellationToken);
        if (loja is null || loja.Id != id)
            return ResultadoLoja.NaoEncontrada;

        if (Convert.ToBase64String(loja.Versao) != versao)
            return ResultadoLoja.AlteracaoConcorrente;

        var fotos = await lojas.RemoverAsync(loja, cancellationToken);
        if (fotos is null)
            return ResultadoLoja.AlteracaoConcorrente;
        foreach (var foto in fotos)
            imagens.Excluir(foto);
        return ResultadoLoja.Sucesso;
    }

    private async Task<ResultadoLoja> SalvarPerfilAsync(Loja loja, SalvarPerfil comando, bool criando,
        CancellationToken cancellationToken)
    {
        var (perfil, foto, removerFoto, _) = comando;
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

            AtualizarPerfil(loja, perfil);
            if (criando)
                lojas.Adicionar(loja);
            else
                lojas.MarcarEdicao(loja);
            cancellationToken.ThrowIfCancellationRequested();
            var resultado = await lojas.SalvarAsync(CancellationToken.None);
            if (criando && resultado == ResultadoLoja.SlugEmUso)
            {
                loja.DefinirSlug(ComSufixo(loja.Slug));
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

    private static bool PerfilValido(PerfilLoja perfil) =>
        !string.IsNullOrWhiteSpace(perfil.NomeFantasia) && perfil.NomeFantasia.Trim().Length <= 150 &&
        Loja.DivulgacaoValida(perfil.WhatsAppNormalizado(), Opcional(perfil.Instagram)?.TrimStart('@'),
            perfil.EmailPublico, Opcional(perfil.Pinterest)?.TrimStart('@'), perfil.ExibirWhatsApp,
            perfil.ExibirInstagram, perfil.ExibirEmail, perfil.ExibirPinterest);

    private static void AtualizarPerfil(Loja loja, PerfilLoja perfil) =>
        loja.AtualizarPerfil(perfil.NomeFantasia, Opcional(perfil.Apresentacao), perfil.WhatsAppNormalizado(),
            Opcional(perfil.Instagram)?.TrimStart('@'), Opcional(perfil.EmailPublico),
            Opcional(perfil.Pinterest)?.TrimStart('@'), perfil.AceitaEncomendas, perfil.ExibirWhatsApp,
            perfil.ExibirInstagram, perfil.ExibirEmail, perfil.ExibirPinterest);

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
