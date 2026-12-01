namespace FAM.Domain.Entities;

/// <summary>
/// Nota de 1 a 5 estrelas dada a um produto por um usuário logado. Cada conta tem uma avaliação por produto.
/// A avaliação não é verificada: a compra é combinada fora da plataforma.
/// </summary>
public sealed class Avaliacao
{
    public const int NotaMinima = 1;
    public const int NotaMaxima = 5;

    private Avaliacao() { }

    public Avaliacao(Guid produtoId, string usuarioId, int nota, DateTime agora)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(usuarioId);
        ProdutoId = produtoId;
        UsuarioId = usuarioId;
        CriadaEm = agora;
        AlterarNota(nota, agora);
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ProdutoId { get; private set; }
    public string UsuarioId { get; private set; } = null!;
    public int Nota { get; private set; }
    public DateTime CriadaEm { get; private set; }
    public DateTime AtualizadaEm { get; private set; }

    public static bool NotaValida(int nota) => nota is >= NotaMinima and <= NotaMaxima;

    public void AlterarNota(int nota, DateTime agora)
    {
        if (!NotaValida(nota))
            throw new ArgumentOutOfRangeException(nameof(nota), "A nota deve ser de 1 a 5 estrelas.");

        Nota = nota;
        AtualizadaEm = agora;
    }
}
