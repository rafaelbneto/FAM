using FAM.Infra.CrossCutting.IoC;

var reconciliar = args.Length > 0 && args[0] == "reconciliar-imagens";
var opcoes = reconciliar ? args[1..] : args;
var aplicar = reconciliar && opcoes.Contains("--aplicar", StringComparer.Ordinal);
if (aplicar)
    opcoes = opcoes.Where(opcao => opcao != "--aplicar").ToArray();

var builder = WebApplication.CreateBuilder(opcoes);
builder.Services.AddControllersWithViews();
builder.Services.AddFam(builder.Configuration);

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
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

await app.RunAsync();
