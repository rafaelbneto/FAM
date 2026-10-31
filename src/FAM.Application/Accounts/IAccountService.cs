namespace FAM.Application.Accounts;

public interface IAccountService
{
    Task<AccountDto?> GetAccountAsync(string userId);
    Task<AccountResult> RegisterAsync(string email, string password);
    Task<AccountResult> LoginAsync(string email, string password);
    Task LogoutAsync();
}

public sealed record AccountDto(string Id, string Email);

public sealed record AccountError(string Code, string Message);

public sealed record AccountResult(bool Succeeded, IReadOnlyList<AccountError> Errors)
{
    public static AccountResult Success() => new(true, Array.Empty<AccountError>());
    public static AccountResult Failure(string code, string message) =>
        new(false, new[] { new AccountError(code, message) });
}
