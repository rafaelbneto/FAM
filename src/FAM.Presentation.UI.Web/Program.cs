using System.Security.Claims;
using System.Threading.RateLimiting;
using FAM.Infra.CrossCutting.IoC;
using FAM.Presentation.UI.Web.Models;

var reconciliar = args.Length > 0 && args[0] == "reconciliar-imagens";
var opcoes = reconciliar ? args[1..] : args;
var aplicar = reconciliar && opcoes.Contains("--aplicar", StringComparer.Ordinal);
if (aplicar)
    opcoes = opcoes.Where(opcao => opcao != "--aplicar").ToArray();

var builder = WebApplication.CreateBuilder(opcoes);
builder.Services.AddControllersWithViews();
builder.Services.AddFam(builder.Configuration);
builder.Services.AddRateLimiter(opcoes =>
{
    opcoes.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    opcoes.AddPolicy(LimitesRequisicao.Interacoes, contexto => RateLimitPartition.GetFixedWindowLimiter(
        contexto.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? contexto.Connection.RemoteIpAddress?.ToString() ?? "anonimo",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(10) }));
    opcoes.OnRejected = (rejeicao, cancelamento) =>
    {
        rejeicao.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        return new ValueTask(rejeicao.HttpContext.Response.WriteAsync(
            "Muitas tentativas em pouco tempo. Aguarde alguns minutos e tente novamente.", cancelamento));
    };
});

await using var app = builder.Build();

if (reconciliar)
{
    Environment.ExitCode = await app.Services.ReconciliarImagensAsync(app.Environment.EnvironmentName, aplicar);
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseWhen(
    context => HttpMethods.IsGet(context.Request.Method) &&
        !context.Request.Path.StartsWithSegments("/fotos") &&
        !context.Request.Path.StartsWithSegments("/minha-loja/cep") &&
        context.Request.GetTypedHeaders().Accept.Any(tipo =>
            tipo.MediaType.Equals("text/html", StringComparison.OrdinalIgnoreCase) && (tipo.Quality ?? 1) > 0),
    paginas => paginas.UseStatusCodePagesWithReExecute("/Home/PaginaNaoEncontrada"));

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

await app.RunAsync();
