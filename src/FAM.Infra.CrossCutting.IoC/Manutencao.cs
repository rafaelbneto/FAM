using FAM.Infra.Data.Imagens;
using Microsoft.Extensions.DependencyInjection;

namespace FAM.Infra.CrossCutting.IoC;

public static class Manutencao
{
    public static async Task<int> ReconciliarImagensAsync(this IServiceProvider servicos, string ambiente, bool aplicar)
    {
        await using var escopo = servicos.CreateAsyncScope();
        var reconciliacao = escopo.ServiceProvider.GetRequiredService<ReconciliacaoImagens>();
        return await reconciliacao.ExecutarAsync(ambiente, aplicar, Console.Out);
    }
}
