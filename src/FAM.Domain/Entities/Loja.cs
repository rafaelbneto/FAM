namespace FAM.Domain.Entities;

public sealed class Loja
{
    private Loja() { }

    public Loja(string usuarioId, string nomeFantasia, string slug, Endereco endereco,
        string? apresentacao = null, string? fotoChave = null, string? whatsApp = null,
        string? instagram = null, string? emailPublico = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(usuarioId);
        ArgumentNullException.ThrowIfNull(endereco);

        UsuarioId = usuarioId;
        Endereco = endereco;
        FotoChave = fotoChave;
        AtualizarPerfil(nomeFantasia, slug, apresentacao, whatsApp, instagram, emailPublico);
    }

    public void AtualizarPerfil(string nomeFantasia, string slug, string? apresentacao,
        string? whatsApp, string? instagram, string? emailPublico)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nomeFantasia);
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);

        NomeFantasia = nomeFantasia.Trim();
        Slug = slug.Trim().ToLowerInvariant();
        Apresentacao = apresentacao;
        WhatsApp = whatsApp;
        Instagram = instagram;
        EmailPublico = emailPublico;
    }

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

    public void AtualizarDivulgacao(string? pinterest, bool aceitaEncomendas, bool exibirWhatsApp,
        bool exibirInstagram, bool exibirEmail, bool exibirPinterest)
    {
        Pinterest = pinterest;
        AceitaEncomendas = aceitaEncomendas;
        ExibirWhatsApp = exibirWhatsApp;
        ExibirInstagram = exibirInstagram;
        ExibirEmail = exibirEmail;
        ExibirPinterest = exibirPinterest;
    }

    public void DefinirFoto(string? chave) => FotoChave = chave;
}
