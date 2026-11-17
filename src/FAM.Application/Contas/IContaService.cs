namespace FAM.Application.Contas;

public interface IContaService
{
    Task<IReadOnlyList<ErroCadastro>> CadastrarAsync(string nome, string email, string senha);
    Task<bool> EntrarAsync(string email, string senha);
    Task SairAsync();
}

public sealed record ErroCadastro(string Mensagem, bool EmailDuplicado = false);
