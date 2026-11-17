namespace FAM.Domain.Entities;

public sealed class Endereco
{
    public Endereco(string cep, string logradouro, string numero, string bairro, string cidade,
        string uf, string? complemento = null)
    {
        Atualizar(cep, logradouro, numero, bairro, cidade, uf, complemento);
    }

    public void Atualizar(string cep, string logradouro, string numero, string bairro, string cidade,
        string uf, string? complemento)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cep);
        ArgumentException.ThrowIfNullOrWhiteSpace(logradouro);
        ArgumentException.ThrowIfNullOrWhiteSpace(numero);
        ArgumentException.ThrowIfNullOrWhiteSpace(bairro);
        ArgumentException.ThrowIfNullOrWhiteSpace(cidade);
        ArgumentException.ThrowIfNullOrWhiteSpace(uf);

        Cep = cep.Trim().Replace("-", string.Empty, StringComparison.Ordinal);
        Logradouro = logradouro.Trim();
        Numero = numero.Trim();
        Bairro = bairro.Trim();
        Cidade = cidade.Trim();
        Uf = uf.Trim().ToUpperInvariant();
        Complemento = complemento?.Trim();
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid LojaId { get; private set; }
    public string Cep { get; private set; } = null!;
    public string Logradouro { get; private set; } = null!;
    public string Numero { get; private set; } = null!;
    public string? Complemento { get; private set; }
    public string Bairro { get; private set; } = null!;
    public string Cidade { get; private set; } = null!;
    public string Uf { get; private set; } = null!;
}
