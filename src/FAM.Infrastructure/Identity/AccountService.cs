using FAM.Application.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FAM.Infrastructure.Identity;

public sealed class AccountService(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn) : IAccountService
{
    private static AccountResult DuplicateEmail() =>
        AccountResult.Failure("DuplicateEmail", "Este e-mail já está cadastrado");

    public async Task<AccountResult> RegisterAsync(string email, string password)
    {
        email = email.Trim();
        var user = new ApplicationUser { Email = email, UserName = email };
        IdentityResult result;
        try
        {
            result = await users.CreateAsync(user, password);
        }
        catch (DbUpdateException exception) when (IsDuplicateUserName(exception))
        {
            // Another request may create the same normalized username after validation.
            return DuplicateEmail();
        }

        if (!result.Succeeded)
        {
            if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
                return DuplicateEmail();

            return new AccountResult(false, result.Errors.Select(error =>
                new AccountError(error.Code, error.Description)).ToArray());
        }

        await signIn.SignInAsync(user, isPersistent: false);
        return AccountResult.Success();
    }

    public async Task<AccountResult> LoginAsync(string email, string password)
    {
        var result = await signIn.PasswordSignInAsync(
            email.Trim(), password, isPersistent: false, lockoutOnFailure: true);

        if (result.Succeeded) return AccountResult.Success();
        if (result.IsLockedOut)
            return AccountResult.Failure("LockedOut", "Conta temporariamente bloqueada. Tente novamente em cinco minutos.");

        return AccountResult.Failure("InvalidCredentials", "E-mail ou senha inválidos");
    }

    public Task LogoutAsync() => signIn.SignOutAsync();

    public async Task<AccountDto?> GetAccountAsync(string userId)
    {
        var user = await users.FindByIdAsync(userId);
        return user is null ? null : new AccountDto(user.Id, user.Email ?? string.Empty);
    }

    private static bool IsDuplicateUserName(DbUpdateException exception) =>
        exception.InnerException is SqlException sql && sql.Errors.Cast<SqlError>().Any(error =>
            error.Number is 2601 or 2627 &&
            error.Message.Contains("'UserNameIndex'", StringComparison.Ordinal) &&
            error.Message.Contains("'dbo.AspNetUsers'", StringComparison.Ordinal));
}
