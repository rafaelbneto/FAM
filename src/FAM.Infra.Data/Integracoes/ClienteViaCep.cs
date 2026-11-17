using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FAM.Application.Lojas.Cep;

namespace FAM.Infra.Data.Integracoes;

public sealed class ClienteViaCep(HttpClient cliente) : IConsultaCep
{
    public async Task<ResultadoConsultaCep> ConsultarAsync(string cep, CancellationToken cancellationToken)
    {
        try
        {
            var endereco = await cliente.GetFromJsonAsync<EnderecoViaCep>($"{cep}/json/", cancellationToken);
            if (endereco is null || endereco.Erro.ValueKind == JsonValueKind.True ||
                endereco.Erro is { ValueKind: JsonValueKind.String } erro && erro.GetString() == "true")
                return new(EstadoConsultaCep.Inexistente);

            return new(EstadoConsultaCep.Encontrado,
                new(endereco.Logradouro, endereco.Bairro, endereco.Localidade, endereco.Uf));
        }
        catch (HttpRequestException erro) when (erro.StatusCode == HttpStatusCode.NotFound)
        {
            return new(EstadoConsultaCep.Inexistente);
        }
        catch (Exception erro) when (!cancellationToken.IsCancellationRequested &&
            erro is HttpRequestException or JsonException or OperationCanceledException or NotSupportedException)
        {
            return new(EstadoConsultaCep.Indisponivel);
        }
    }

    private sealed record EnderecoViaCep(string? Logradouro, string? Bairro, string? Localidade, string? Uf,
        JsonElement Erro);
}
