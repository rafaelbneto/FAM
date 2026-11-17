using FAM.Application.Contas;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FAM.Infra.Data.Identity;

public sealed class ContaService(
    UserManager<ApplicationUser> usuarios,
    SignInManager<ApplicationUser> sessao) : IContaService
{
    public async Task<IReadOnlyList<ErroCadastro>> CadastrarAsync(string nome, string email, string senha)
    {
        email = email.Trim();
        var usuario = new ApplicationUser
        {
            Nome = nome.Trim(),
            Email = email,
            UserName = email
        };

        IdentityResult resultado;
        try
        {
            resultado = await usuarios.CreateAsync(usuario, senha);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 } sql
            && (sql.Message.Contains("EmailIndex", StringComparison.Ordinal)
                || sql.Message.Contains("UserNameIndex", StringComparison.Ordinal)))
        {
            return [EmailDuplicado()];
        }

        return resultado.Errors.Select(erro =>
            erro.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName)
                ? EmailDuplicado()
                : new ErroCadastro(erro.Description)).Distinct().ToArray();
    }

    public async Task<bool> EntrarAsync(string email, string senha)
    {
        var usuario = await usuarios.FindByEmailAsync(email.Trim());
        if (usuario is null)
        {
            return false;
        }

        var resultado = await sessao.PasswordSignInAsync(usuario, senha, isPersistent: false, lockoutOnFailure: true);
        return resultado.Succeeded;
    }

    public Task SairAsync() => sessao.SignOutAsync();

    private static ErroCadastro EmailDuplicado() => new("Este e-mail já está cadastrado.", EmailDuplicado: true);
}
