namespace FAM.Domain.Entities;

public enum CategoriaProduto
{
    Ceramica = 1,
    Croche = 2,
    Bordado = 3,
    Costura = 4,
    Outros = 5,
    Macrame = 6,
    Madeira = 7,
    Bijuterias = 8,
    VelasArtesanais = 9,
    PapelariaArtesanal = 10
}

public enum DisponibilidadeProduto { ProntaEntrega = 1, SobEncomenda }

public sealed class Produto
{
    private Produto() { }

    public Produto(Guid lojaId) => LojaId = lojaId;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid LojaId { get; private set; }
    public Loja Loja { get; private set; } = null!;
    public string Nome { get; private set; } = null!;
    public string Descricao { get; private set; } = null!;
    public CategoriaProduto Categoria { get; private set; }
    public decimal Preco { get; private set; }
    public DisponibilidadeProduto Disponibilidade { get; private set; }
    public bool Personalizavel { get; private set; }
    public bool Publicado { get; private set; } = true;
    public byte[] Versao { get; private set; } = [];
    private readonly List<FotoProduto> fotos = [];
    public IReadOnlyCollection<FotoProduto> Fotos => fotos.AsReadOnly();

    public void Atualizar(string nome, string descricao, CategoriaProduto categoria, decimal preco,
        DisponibilidadeProduto disponibilidade, bool personalizavel)
    {
        if (!DadosValidos(nome, descricao, categoria, preco, disponibilidade))
            throw new ArgumentException("Os dados do produto são inválidos.");

        Nome = nome.Trim();
        Descricao = descricao.Trim();
        Categoria = categoria;
        Preco = preco;
        Disponibilidade = disponibilidade;
        Personalizavel = personalizavel;
    }

    public static bool DadosValidos(string nome, string descricao, CategoriaProduto categoria, decimal preco,
        DisponibilidadeProduto disponibilidade) =>
        !string.IsNullOrWhiteSpace(nome) && nome.Trim().Length <= 150 &&
        !string.IsNullOrWhiteSpace(descricao) && descricao.Trim().Length <= 3000 &&
        Enum.IsDefined(categoria) && Enum.IsDefined(disponibilidade) &&
        preco is >= 0.01m and <= 999999.99m && decimal.Round(preco, 2) == preco;

    public void DefinirGaleria(IReadOnlyList<Guid> ids)
    {
        if (ids.Count is < 1 or > 5 || ids.Contains(Guid.Empty) || ids.Distinct().Count() != ids.Count)
            throw new ArgumentException("A galeria deve ter de uma a cinco fotos distintas.", nameof(ids));

        fotos.RemoveAll(foto => !ids.Contains(foto.Id));
        var existentes = fotos.ToDictionary(foto => foto.Id);
        for (var ordem = 0; ordem < ids.Count; ordem++)
        {
            var id = ids[ordem];
            if (existentes.TryGetValue(id, out var foto))
                foto.Ordenar(ordem);
            else
                fotos.Add(new FotoProduto(id, ordem));
        }
    }

    /// <summary>Momento em que o produto foi suspenso automaticamente por denúncias. Nulo quando não está suspenso.</summary>
    public DateTime? SuspensoEm { get; private set; }

    /// <summary>Momento da última reativação feita pelo administrador. Denúncias anteriores deixam de contar.</summary>
    public DateTime? ReativadoEm { get; private set; }

    public bool Suspenso => SuspensoEm is not null;

    public void DefinirPublicacao(bool publicado)
    {
        if (publicado && Suspenso)
            throw new InvalidOperationException("Um produto suspenso por denúncias só pode ser reativado pelo administrador.");

        Publicado = publicado;
    }
}

public sealed class FotoProduto
{
    public FotoProduto(Guid id, int ordem)
    {
        Id = id;
        Ordem = ordem;
    }

    public Guid Id { get; private set; }
    public Guid ProdutoId { get; private set; }
    public int Ordem { get; private set; }
    internal void Ordenar(int ordem) => Ordem = ordem;
}
