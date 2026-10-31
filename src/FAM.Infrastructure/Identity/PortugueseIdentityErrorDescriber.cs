using Microsoft.AspNetCore.Identity;

namespace FAM.Infrastructure.Identity;

public sealed class PortugueseIdentityErrorDescriber : IdentityErrorDescriber
{
    private static IdentityError Error(string code, string description) => new() { Code = code, Description = description };

    public override IdentityError DefaultError() => Error(nameof(DefaultError), "Não foi possível concluir a operação.");
    public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), "Informe um e-mail válido.");
    public override IdentityError InvalidUserName(string? userName) => Error(nameof(InvalidUserName), "O e-mail contém caracteres não permitidos.");
    public override IdentityError DuplicateEmail(string email) => Error(nameof(DuplicateEmail), "Este e-mail já está cadastrado");
    public override IdentityError DuplicateUserName(string userName) => Error(nameof(DuplicateUserName), "Este e-mail já está cadastrado");
    public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort), $"A senha deve ter pelo menos {length} caracteres.");
    public override IdentityError PasswordRequiresNonAlphanumeric() => Error(nameof(PasswordRequiresNonAlphanumeric), "A senha deve conter um caractere especial.");
    public override IdentityError PasswordRequiresDigit() => Error(nameof(PasswordRequiresDigit), "A senha deve conter um número.");
    public override IdentityError PasswordRequiresLower() => Error(nameof(PasswordRequiresLower), "A senha deve conter uma letra minúscula.");
    public override IdentityError PasswordRequiresUpper() => Error(nameof(PasswordRequiresUpper), "A senha deve conter uma letra maiúscula.");
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => Error(nameof(PasswordRequiresUniqueChars), $"A senha deve conter pelo menos {uniqueChars} caracteres distintos.");
}
