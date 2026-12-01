using FAM.Application.Avaliacoes;
using FAM.Application.Contas;
using FAM.Application.Denuncias;
using FAM.Application.Imagens;
using FAM.Application.Produtos;
using FAM.Application.Lojas;
using FAM.Application.Lojas.Cep;
using FAM.Infra.Data.Identity;
using FAM.Infra.Data.Imagens;
using FAM.Infra.Data.Integracoes;
using FAM.Infra.Data.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FAM.Infra.CrossCutting.IoC;

public static class DependencyInjection
{
    public static IServiceCollection AddFam(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection antes de iniciar a aplicação.");
        }

        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
        services.AddIdentity<ApplicationUser, IdentityRole>(options => options.User.RequireUniqueEmail = true)
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddErrorDescriber<DescritorErrosIdentity>();
        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Conta/Login";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
        });
        services.AddScoped<IContaService, ContaService>();
        services.AddScoped<ILojaRepository, LojaRepository>();
        services.AddScoped<LojaService>();
        services.AddScoped<ICatalogoRepository, CatalogoRepository>();
        services.AddScoped<CatalogoService>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IDenunciaRepository, DenunciaRepository>();
        services.AddScoped<DenunciaService>();
        services.AddScoped<IAvaliacaoRepository, AvaliacaoRepository>();
        services.AddScoped<AvaliacaoService>();
        services.AddSingleton<ArquivoImagens>();
        services.AddSingleton<IArquivoImagens>(provider => provider.GetRequiredService<ArquivoImagens>());
        services.AddScoped<ReconciliacaoImagens>();
        services.AddHttpClient<IConsultaCep, ClienteViaCep>(cliente =>
        {
            cliente.BaseAddress = new Uri("https://viacep.com.br/ws/");
            cliente.Timeout = TimeSpan.FromSeconds(5);
        });

        return services;
    }
}
