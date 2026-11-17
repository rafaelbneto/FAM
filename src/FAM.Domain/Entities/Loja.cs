namespace FAM.Domain.Entities;

public sealed class Loja
{
    private Loja() { }

    public Loja(string usuarioId, string nomeFantasia, string slug, Endereco endereco,
        string? apresentacao = null, string? fotoChave = null, string? whatsApp = null,
        string? instagram = null, string? emailPublico = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(usuarioId);
        ArgumentException.ThrowIfNullOrWhiteSpace(nomeFantasia);
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);
        ArgumentNullException.ThrowIfNull(endereco);

        UsuarioId = usuarioId;
        NomeFantasia = nomeFantasia.Trim();
        Slug = slug.Trim().ToLowerInvariant();
        Endereco = endereco;
        Apresentacao = apresentacao;
        FotoChave = fotoChave;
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
    public Endereco Endereco { get; private set; } = null!;
}
