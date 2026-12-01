namespace FAM.Domain.Entities;

public enum MotivoDenuncia
{
    NaoArtesanal = 1,
    Golpe = 2,
    ConteudoImproprio = 3,
    InformacoesFalsas = 4,
    Outro = 5
}

/// <summary>Denúncia de um produto feita por um usuário logado. Cada conta denuncia um produto uma única vez.</summary>
public sealed class Denuncia
{
    private Denuncia() { }

    public Denuncia(Guid produtoId, string usuarioId, MotivoDenuncia motivo, DateTime criadaEm)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(usuarioId);
        if (!Enum.IsDefined(motivo))
            throw new ArgumentException("Motivo de denúncia inválido.", nameof(motivo));

        ProdutoId = produtoId;
        UsuarioId = usuarioId;
        Motivo = motivo;
        CriadaEm = criadaEm;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ProdutoId { get; private set; }
    public string UsuarioId { get; private set; } = null!;
    public MotivoDenuncia Motivo { get; private set; }
    public DateTime CriadaEm { get; private set; }
}

/// <summary>Regras que suspendem um produto automaticamente quando ele recebe muitas denúncias.</summary>
public static class RegrasSuspensao
{
    public static IReadOnlyList<(TimeSpan Janela, int Limite)> Limites { get; } =
    [
        (TimeSpan.FromHours(1), 5),
        (TimeSpan.FromHours(24), 15),
        (TimeSpan.FromDays(7), 30)
    ];

    public static TimeSpan MaiorJanela { get; } = Limites.Max(limite => limite.Janela);

    /// <summary>
    /// Indica se as denúncias recebidas atingem algum limite. Denúncias anteriores à última reativação não contam.
    /// </summary>
    public static bool DeveSuspender(IEnumerable<DateTime> denuncias, DateTime agora, DateTime? reativadoEm)
    {
        var datas = denuncias.Where(data => data <= agora && (reativadoEm is null || data > reativadoEm)).ToArray();
        return Limites.Any(limite => datas.Count(data => data > agora - limite.Janela) >= limite.Limite);
    }
}
