using Microsoft.AspNetCore.Identity;

namespace FAM.Infra.Data.Identity;

public sealed class ApplicationUser : IdentityUser
{
    public string Nome { get; set; } = string.Empty;
    public string? Cpf { get; set; }
    public string? Cnpj { get; set; }
}
