using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using FAM.Application.Lojas;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FAM.Presentation.UI.Web.Models;

public sealed class FormularioLoja : IValidatableObject
{
    private const string CampoObrigatorio = "Preencha o campo {0}.";
    private const string LimiteDeCaracteres = "O campo {0} deve ter até {1} caracteres.";
    private const string SiglasUf = "AC|AL|AP|AM|BA|CE|DF|ES|GO|MA|MT|MS|MG|PA|PB|PR|PE|PI|RJ|RN|RS|RO|RR|SC|SP|SE|TO";

    public static IReadOnlyList<string> UnidadesFederativas { get; } =
        Array.AsReadOnly(SiglasUf.Split('|').OrderBy(sigla => sigla, StringComparer.Ordinal).ToArray());

    [Required(ErrorMessage = CampoObrigatorio), StringLength(150, ErrorMessage = LimiteDeCaracteres)]
    [Display(Name = "Nome de exibição")]
    public string NomeFantasia { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = LimiteDeCaracteres), Display(Name = "Apresentação")]
    public string? Apresentacao { get; set; }

    [Required(ErrorMessage = CampoObrigatorio), Display(Name = "CEP")]
    [RegularExpression("[0-9]{5}-?[0-9]{3}", ErrorMessage = "Informe um CEP com 8 dígitos.")]
    public string Cep { get; set; } = string.Empty;

    [Required(ErrorMessage = CampoObrigatorio), StringLength(200, ErrorMessage = LimiteDeCaracteres)]
    public string Logradouro { get; set; } = string.Empty;

    [Required(ErrorMessage = CampoObrigatorio), StringLength(20, ErrorMessage = LimiteDeCaracteres)]
    [Display(Name = "Número")]
    public string Numero { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = LimiteDeCaracteres)]
    public string? Complemento { get; set; }

    [Required(ErrorMessage = CampoObrigatorio), StringLength(100, ErrorMessage = LimiteDeCaracteres)]
    public string Bairro { get; set; } = string.Empty;

    [Required(ErrorMessage = CampoObrigatorio), StringLength(100, ErrorMessage = LimiteDeCaracteres)]
    public string Cidade { get; set; } = string.Empty;

    [Required(ErrorMessage = CampoObrigatorio), Display(Name = "UF")]
    [RegularExpression("(?i:" + SiglasUf + ")",
        ErrorMessage = "Informe uma UF brasileira válida.")]
    public string Uf { get; set; } = string.Empty;

    [StringLength(30, ErrorMessage = LimiteDeCaracteres), Display(Name = "WhatsApp")]
    public string? WhatsApp { get; set; }

    [RegularExpression("@?[a-zA-Z0-9._]{1,30}", ErrorMessage = "Informe o usuário do Instagram.")]
    public string? Instagram { get; set; }

    [StringLength(256, ErrorMessage = LimiteDeCaracteres), Display(Name = "E-mail público")]
    [EmailAddress(ErrorMessage = "Informe um e-mail público válido.")]
    public string? EmailPublico { get; set; }

    [RegularExpression("@?[a-zA-Z0-9_]{1,30}", ErrorMessage = "Informe o usuário do Pinterest.")]
    public string? Pinterest { get; set; }

    public bool AceitaEncomendas { get; set; }
    public bool ExibirWhatsApp { get; set; }
    public bool ExibirInstagram { get; set; }
    public bool ExibirEmail { get; set; }
    public bool ExibirPinterest { get; set; }
    public string? Versao { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(WhatsApp) &&
            (!Regex.IsMatch(WhatsApp, @"\A\+?[0-9()\s.-]+\z") ||
             !Regex.IsMatch(WhatsAppNormalizado(), @"\A[1-9][0-9]{9,14}\z")))
        {
            yield return new ValidationResult("Informe o WhatsApp com código do país, DDD e número.", [nameof(WhatsApp)]);
        }

        foreach (var canal in new[] { (ExibirWhatsApp, WhatsApp, nameof(WhatsApp)),
            (ExibirInstagram, Instagram, nameof(Instagram)), (ExibirEmail, EmailPublico, nameof(EmailPublico)),
            (ExibirPinterest, Pinterest, nameof(Pinterest)) })
        {
            if (canal.Item1 && string.IsNullOrWhiteSpace(canal.Item2))
                yield return new ValidationResult("Preencha o contato antes de exibi-lo.", [canal.Item3]);
        }
    }

    public static FormularioLoja DaLoja(LojaPrivada loja) => new()
    {
        Versao = loja.Versao,
        NomeFantasia = loja.Perfil.NomeFantasia,
        Apresentacao = loja.Perfil.Apresentacao,
        Cep = loja.Perfil.Cep,
        Logradouro = loja.Perfil.Logradouro,
        Numero = loja.Perfil.Numero,
        Complemento = loja.Perfil.Complemento,
        Bairro = loja.Perfil.Bairro,
        Cidade = loja.Perfil.Cidade,
        Uf = loja.Perfil.Uf,
        WhatsApp = loja.Perfil.WhatsApp,
        Instagram = loja.Perfil.Instagram,
        EmailPublico = loja.Perfil.EmailPublico,
        Pinterest = loja.Perfil.Pinterest,
        AceitaEncomendas = loja.Perfil.AceitaEncomendas,
        ExibirWhatsApp = loja.Perfil.ExibirWhatsApp,
        ExibirInstagram = loja.Perfil.ExibirInstagram,
        ExibirEmail = loja.Perfil.ExibirEmail,
        ExibirPinterest = loja.Perfil.ExibirPinterest,
    };

    public SalvarPerfil ParaComando(Stream? foto) => new(new PerfilLoja(
        NomeFantasia, Apresentacao, Cep, Logradouro,
        Numero, Complemento, Bairro, Cidade,
        Uf, WhatsApp, Instagram, EmailPublico,
        Pinterest, AceitaEncomendas, ExibirWhatsApp, ExibirInstagram,
        ExibirEmail, ExibirPinterest), foto, RemoverFoto, Versao);

    public IFormFile? FotoPerfil { get; set; }
    public bool RemoverFoto { get; set; }

    [BindNever]
    public Guid? Id { get; set; }

    [BindNever]
    public bool TemFoto { get; set; }

    private string WhatsAppNormalizado() => Regex.Replace(WhatsApp ?? "", "[^0-9]", string.Empty);
}
