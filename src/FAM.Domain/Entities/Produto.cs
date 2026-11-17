namespace FAM.Domain.Entities;

public enum CategoriaProduto { Ceramica = 1, Croche, Bordado, Costura, Outros }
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
    public ICollection<FotoProduto> Fotos { get; } = new List<FotoProduto>();

    public void Atualizar(string nome, string descricao, CategoriaProduto categoria, decimal preco,
        DisponibilidadeProduto disponibilidade, bool personalizavel)
    {
        Nome = nome.Trim();
        Descricao = descricao.Trim();
        Categoria = categoria;
        Preco = preco;
        Disponibilidade = disponibilidade;
        Personalizavel = personalizavel;
    }

    public void DefinirPublicacao(bool publicado) => Publicado = publicado;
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
    public void Ordenar(int ordem) => Ordem = ordem;
}
