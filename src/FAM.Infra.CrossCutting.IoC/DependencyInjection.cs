using FAM.Application;
using FAM.Application.Contas;
using FAM.Domain;
using FAM.Domain.Core.Mediator;
using FAM.Infra.CrossCutting.Bus;
using FAM.Infra.Data.Identity;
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
            .AddEntityFrameworkStores<ApplicationDbContext>();
        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Conta/Login";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
        });
        services.AddScoped<IContaService, ContaService>();
        services.AddMediatR(options => options.RegisterServicesFromAssembly(typeof(DomainAssemblyMarker).Assembly));
        services.AddScoped<IMediatorHandler, InMemoryBus>();
        services.AddAutoMapper(options => options.LicenseKey = configuration["AutoMapper:LicenseKey"],
            typeof(ApplicationAssemblyMarker));

        return services;
    }
}
