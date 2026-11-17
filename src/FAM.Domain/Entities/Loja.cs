namespace FAM.Domain.Entities;

public sealed class Loja
{
    private Loja() { }

    public Loja(string usuarioId, string slug, Endereco endereco)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(usuarioId);
        ArgumentNullException.ThrowIfNull(endereco);

        UsuarioId = usuarioId;
        Endereco = endereco;
        DefinirSlug(slug);
    }

    public void DefinirSlug(string slug)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);
        Slug = slug.Trim().ToLowerInvariant();
    }

    public void AtualizarPerfil(string nomeFantasia, string? apresentacao, string? whatsApp, string? instagram,
        string? emailPublico, string? pinterest, bool aceitaEncomendas, bool exibirWhatsApp,
        bool exibirInstagram, bool exibirEmail, bool exibirPinterest)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nomeFantasia);
        if (!DivulgacaoValida(whatsApp, instagram, emailPublico, pinterest,
            exibirWhatsApp, exibirInstagram, exibirEmail, exibirPinterest))
            throw new ArgumentException("Preencha os contatos que serão exibidos.");

        NomeFantasia = nomeFantasia.Trim();
        Apresentacao = apresentacao;
        WhatsApp = whatsApp;
        Instagram = instagram;
        EmailPublico = emailPublico;
        Pinterest = pinterest;
        AceitaEncomendas = aceitaEncomendas;
        ExibirWhatsApp = exibirWhatsApp;
        ExibirInstagram = exibirInstagram;
        ExibirEmail = exibirEmail;
        ExibirPinterest = exibirPinterest;
    }

    public static bool DivulgacaoValida(string? whatsApp, string? instagram, string? emailPublico,
        string? pinterest, bool exibirWhatsApp, bool exibirInstagram, bool exibirEmail, bool exibirPinterest) =>
        (!exibirWhatsApp || !string.IsNullOrWhiteSpace(whatsApp)) &&
        (!exibirInstagram || !string.IsNullOrWhiteSpace(instagram)) &&
        (!exibirEmail || !string.IsNullOrWhiteSpace(emailPublico)) &&
        (!exibirPinterest || !string.IsNullOrWhiteSpace(pinterest));

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string UsuarioId { get; private set; } = null!;
    public string NomeFantasia { get; private set; } = null!;
    public string Slug { get; private set; } = null!;
    public string? Apresentacao { get; private set; }
    public string? FotoChave { get; private set; }
    public string? WhatsApp { get; private set; }
    public string? Instagram { get; private set; }
    public string? EmailPublico { get; private set; }
    public string? Pinterest { get; private set; }
    public bool AceitaEncomendas { get; private set; }
    public bool ExibirWhatsApp { get; private set; }
    public bool ExibirInstagram { get; private set; }
    public bool ExibirEmail { get; private set; }
    public bool ExibirPinterest { get; private set; }
    public byte[] Versao { get; private set; } = [];
    public Endereco Endereco { get; private set; } = null!;

    public void DefinirFoto(string? chave) => FotoChave = chave;
}
