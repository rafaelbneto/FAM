namespace FAM.Application.Contas;

public interface IContaService
{
    Task<IReadOnlyList<ErroCadastro>> CadastrarAsync(string nome, string email, string senha);
    Task<bool> EntrarAsync(string email, string senha);
    Task SairAsync();
    Task<DadosConta?> BuscarAsync(string usuarioId);
    Task<ResultadoConta> AtualizarDadosAsync(string usuarioId, string nome, string email, string? senhaAtual);
    Task<ResultadoConta> AlterarSenhaAsync(string usuarioId, string senhaAtual, string novaSenha);
}

public sealed record ErroCadastro(string Mensagem, bool EmailDuplicado = false);

public sealed record DadosConta(string Nome, string Email);

public sealed record ResultadoConta(bool ContaEncontrada, IReadOnlyList<ErroConta> Erros)
{
    public static ResultadoConta NaoEncontrada { get; } = new(false, []);
    public static ResultadoConta Sucesso { get; } = new(true, []);
}

public sealed record ErroConta(string Mensagem, CampoConta? Campo = null);

public enum CampoConta
{
    Email,
    SenhaAtual,
    NovaSenha
}
