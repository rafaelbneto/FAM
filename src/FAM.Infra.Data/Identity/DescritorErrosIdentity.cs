using Microsoft.AspNetCore.Identity;

namespace FAM.Infra.Data.Identity;

/// <summary>Traduz para o português as mensagens de erro geradas pelo ASP.NET Core Identity.</summary>
public sealed class DescritorErrosIdentity : IdentityErrorDescriber
{
    private static IdentityError Erro(string codigo, string descricao) => new() { Code = codigo, Description = descricao };

    public override IdentityError DefaultError() =>
        Erro(nameof(DefaultError), "Não foi possível concluir a operação.");

    public override IdentityError ConcurrencyFailure() =>
        Erro(nameof(ConcurrencyFailure), "A conta foi alterada em outra sessão. Reabra a página e tente novamente.");

    public override IdentityError PasswordMismatch() =>
        Erro(nameof(PasswordMismatch), "Senha incorreta.");

    public override IdentityError InvalidToken() =>
        Erro(nameof(InvalidToken), "O link usado é inválido ou expirou.");

    public override IdentityError InvalidEmail(string? email) =>
        Erro(nameof(InvalidEmail), "Informe um e-mail válido.");

    public override IdentityError InvalidUserName(string? userName) =>
        Erro(nameof(InvalidUserName), "O e-mail contém caracteres não permitidos.");

    public override IdentityError DuplicateEmail(string email) =>
        Erro(nameof(DuplicateEmail), "Este e-mail já está cadastrado.");

    public override IdentityError DuplicateUserName(string userName) =>
        Erro(nameof(DuplicateUserName), "Este e-mail já está cadastrado.");

    public override IdentityError UserLockoutNotEnabled() =>
        Erro(nameof(UserLockoutNotEnabled), "O bloqueio não está habilitado para esta conta.");

    public override IdentityError PasswordTooShort(int length) =>
        Erro(nameof(PasswordTooShort), $"A senha deve ter pelo menos {length} caracteres.");

    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        Erro(nameof(PasswordRequiresNonAlphanumeric), "A senha deve conter pelo menos um símbolo, como ! ou @.");

    public override IdentityError PasswordRequiresDigit() =>
        Erro(nameof(PasswordRequiresDigit), "A senha deve conter pelo menos um número.");

    public override IdentityError PasswordRequiresLower() =>
        Erro(nameof(PasswordRequiresLower), "A senha deve conter pelo menos uma letra minúscula.");

    public override IdentityError PasswordRequiresUpper() =>
        Erro(nameof(PasswordRequiresUpper), "A senha deve conter pelo menos uma letra maiúscula.");

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
        Erro(nameof(PasswordRequiresUniqueChars), $"A senha deve conter pelo menos {uniqueChars} caracteres diferentes.");
}
