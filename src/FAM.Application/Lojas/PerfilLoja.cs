using System.Text.RegularExpressions;
using FAM.Domain.Entities;

namespace FAM.Application.Lojas;

public sealed record PerfilLoja(
    string NomeFantasia, string? Apresentacao, string Cep,
    string Logradouro, string Numero, string? Complemento,
    string Bairro, string Cidade, string Uf,
    string? WhatsApp, string? Instagram, string? EmailPublico,
    string? Pinterest, bool AceitaEncomendas, bool ExibirWhatsApp,
    bool ExibirInstagram, bool ExibirEmail, bool ExibirPinterest)
{
    public bool TemContatoPublico =>
        (ExibirWhatsApp && !string.IsNullOrWhiteSpace(WhatsApp)) ||
        (ExibirInstagram && !string.IsNullOrWhiteSpace(Instagram)) ||
        (ExibirEmail && !string.IsNullOrWhiteSpace(EmailPublico)) ||
        (ExibirPinterest && !string.IsNullOrWhiteSpace(Pinterest));

    internal static PerfilLoja DaLoja(Loja loja) => new(
        loja.NomeFantasia, loja.Apresentacao, loja.Endereco.Cep,
        loja.Endereco.Logradouro, loja.Endereco.Numero, loja.Endereco.Complemento,
        loja.Endereco.Bairro, loja.Endereco.Cidade, loja.Endereco.Uf,
        loja.WhatsApp, loja.Instagram, loja.EmailPublico,
        loja.Pinterest, loja.AceitaEncomendas, loja.ExibirWhatsApp,
        loja.ExibirInstagram, loja.ExibirEmail, loja.ExibirPinterest);

    internal string? WhatsAppNormalizado() => string.IsNullOrWhiteSpace(WhatsApp)
        ? null
        : Regex.Replace(WhatsApp, "[^0-9]", string.Empty);
}

public sealed record SalvarPerfil(PerfilLoja Perfil, Stream? Foto, bool RemoverFoto, string? Versao);

public sealed record LojaPrivada(Guid Id, string Slug, PerfilLoja Perfil, bool TemFoto, string Versao);

public sealed record LojaPublica
{
    public required Guid Id { get; init; }
    public required string NomeFantasia { get; init; }
    public string? Apresentacao { get; init; }
    public required string Cidade { get; init; }
    public required string Uf { get; init; }
    public required string Slug { get; init; }
    public string? WhatsApp { get; init; }
    public string? Instagram { get; init; }
    public string? EmailPublico { get; init; }
    public string? Pinterest { get; init; }
    public bool TemFoto { get; init; }
    public bool AceitaEncomendas { get; init; }

    public bool TemContatos => new[] { WhatsApp, Instagram, EmailPublico, Pinterest }
        .Any(canal => !string.IsNullOrWhiteSpace(canal));
}
