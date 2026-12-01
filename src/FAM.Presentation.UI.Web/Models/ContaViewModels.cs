using System.ComponentModel.DataAnnotations;

namespace FAM.Presentation.UI.Web.Models;

public sealed class CadastroViewModel
{
    public string? ReturnUrl { get; set; }

    [Required(ErrorMessage = "Informe o nome.")]
    [StringLength(150, ErrorMessage = "O nome deve ter até 150 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
    [StringLength(256, ErrorMessage = "O e-mail deve ter até 256 caracteres.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a senha.")]
    [DataType(DataType.Password)]
    public string Senha { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirme a senha.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Senha), ErrorMessage = "As senhas não coincidem.")]
    public string ConfirmacaoSenha { get; set; } = string.Empty;
}

public sealed class LoginViewModel
{
    public string? ReturnUrl { get; set; }

    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
    [StringLength(256, ErrorMessage = "O e-mail deve ter até 256 caracteres.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a senha.")]
    [DataType(DataType.Password)]
    public string Senha { get; set; } = string.Empty;
}

public sealed class MinhaContaViewModel
{
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public string EmailSalvo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o nome.")]
    [StringLength(150, ErrorMessage = "O nome deve ter até 150 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o e-mail.")]
    [StringLength(256, ErrorMessage = "O e-mail deve ter até 256 caracteres.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail válido."), Display(Name = "E-mail de login")]
    public string Email { get; set; } = string.Empty;

    [DataType(DataType.Password), Display(Name = "Senha atual")]
    public string? SenhaAtual { get; set; }
}

public sealed class AlterarSenhaViewModel
{
    [Required(ErrorMessage = "Informe a senha atual.")]
    [DataType(DataType.Password), Display(Name = "Senha atual")]
    public string SenhaAtual { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a nova senha.")]
    [DataType(DataType.Password), Display(Name = "Nova senha")]
    public string NovaSenha { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirme a nova senha.")]
    [DataType(DataType.Password), Display(Name = "Confirme a nova senha")]
    [Compare(nameof(NovaSenha), ErrorMessage = "As senhas não coincidem.")]
    public string ConfirmacaoSenha { get; set; } = string.Empty;
}
