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
        catch (DbUpdateException exception) when (EmailDuplicadoNoBanco(exception))
        {
            return [EmailDuplicado()];
        }

        if (resultado.Succeeded)
        {
            await sessao.SignInAsync(usuario, isPersistent: false);
            return [];
        }

        return resultado.Errors.Select(erro =>
            CodigoEmailDuplicado(erro.Code)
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

    public async Task<DadosConta?> BuscarAsync(string usuarioId)
    {
        var usuario = await usuarios.FindByIdAsync(usuarioId);
        return usuario is null ? null : new DadosConta(usuario.Nome, usuario.Email!);
    }

    public async Task<ResultadoConta> AtualizarDadosAsync(string usuarioId, string nome, string email, string? senhaAtual)
    {
        var usuario = await usuarios.FindByIdAsync(usuarioId);
        if (usuario is null)
            return ResultadoConta.NaoEncontrada;

        email = email.Trim();
        var alterouEmail = !string.Equals(usuario.Email, email, StringComparison.Ordinal);
        if (alterouEmail && !await ConfirmarSenhaAsync(usuario, senhaAtual))
            return SenhaAtualInvalida();

        usuario.Nome = nome.Trim();
        IdentityResult resultado;
        try
        {
            if (alterouEmail)
            {
                usuario.Email = email;
                usuario.UserName = email;
                usuario.EmailConfirmed = false;
                resultado = await usuarios.UpdateSecurityStampAsync(usuario);
            }
            else
            {
                resultado = await usuarios.UpdateAsync(usuario);
            }
        }
        catch (DbUpdateException exception) when (EmailDuplicadoNoBanco(exception))
        {
            return new(true, [new ErroConta(EmailDuplicado().Mensagem, CampoConta.Email)]);
        }

        return await ConcluirAlteracaoAsync(usuario, resultado);
    }

    public async Task<ResultadoConta> AlterarSenhaAsync(string usuarioId, string senhaAtual, string novaSenha)
    {
        var usuario = await usuarios.FindByIdAsync(usuarioId);
        if (usuario is null)
            return ResultadoConta.NaoEncontrada;

        if (!await ConfirmarSenhaAsync(usuario, senhaAtual))
            return SenhaAtualInvalida();

        var resultado = await usuarios.ChangePasswordAsync(usuario, senhaAtual, novaSenha);
        return await ConcluirAlteracaoAsync(usuario, resultado, CampoConta.NovaSenha);
    }

    private async Task<bool> ConfirmarSenhaAsync(ApplicationUser usuario, string? senha)
    {
        if (string.IsNullOrEmpty(senha))
            return false;

        var resultado = await sessao.CheckPasswordSignInAsync(usuario, senha, lockoutOnFailure: true);
        return resultado.Succeeded;
    }

    private async Task<ResultadoConta> ConcluirAlteracaoAsync(ApplicationUser usuario, IdentityResult resultado,
        CampoConta? campo = null)
    {
        if (resultado.Succeeded)
        {
            await sessao.RefreshSignInAsync(usuario);
            return ResultadoConta.Sucesso;
        }

        return new(true, resultado.Errors.Select(erro => erro.Code switch
        {
            nameof(IdentityErrorDescriber.ConcurrencyFailure) =>
                new ErroConta("A conta foi alterada em outra sessão. Reabra a página e tente novamente."),
            nameof(IdentityErrorDescriber.PasswordMismatch) =>
                new ErroConta("Não foi possível confirmar a senha atual.", CampoConta.SenhaAtual),
            _ when CodigoEmailDuplicado(erro.Code) => new ErroConta(EmailDuplicado().Mensagem, CampoConta.Email),
            _ => new ErroConta(erro.Description, campo)
        }).Distinct().ToArray());
    }

    private static ResultadoConta SenhaAtualInvalida() =>
        new(true, [new ErroConta("Não foi possível confirmar a senha atual.", CampoConta.SenhaAtual)]);

    private static bool CodigoEmailDuplicado(string codigo) =>
        codigo is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName);

    private static bool EmailDuplicadoNoBanco(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 } sql &&
        (sql.Message.Contains("EmailIndex", StringComparison.Ordinal) ||
         sql.Message.Contains("UserNameIndex", StringComparison.Ordinal));

    private static ErroCadastro EmailDuplicado() => new("Este e-mail já está cadastrado.", EmailDuplicado: true);
}
