namespace FAM.Application.Lojas.Cep;

public interface IConsultaCep
{
    Task<ResultadoConsultaCep> ConsultarAsync(string cep, CancellationToken cancellationToken);
}

public enum EstadoConsultaCep { Encontrado, Inexistente, Indisponivel }

public sealed record EnderecoConsultado(string? Logradouro, string? Bairro, string? Cidade, string? Uf);

public sealed record ResultadoConsultaCep(EstadoConsultaCep Estado, EnderecoConsultado? Endereco = null);
