using FAM.Domain.Entities;
using FAM.Infra.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FAM.Infra.Data.Imagens;

public sealed class ReconciliacaoImagens(ApplicationDbContext contexto, ArquivoImagens imagens)
{
    public async Task<int> ExecutarAsync(string ambiente, bool aplicar, TextWriter saida)
    {
        await saida.WriteLineAsync($"Ambiente {ambiente} | Pasta {imagens.Pasta} | {(aplicar ? "Execução" : "Simulação")}");

        HashSet<Guid> referenciadas;
        try
        {
            var perfis = await contexto.Lojas.Where(loja => loja.FotoChave != null)
                .Select(loja => loja.FotoChave).ToListAsync();
            referenciadas = (await contexto.Set<FotoProduto>().Select(foto => foto.Id).ToListAsync()).ToHashSet();
            foreach (var chave in perfis)
            {
                if (Guid.TryParseExact(chave, "N", out var id))
                    referenciadas.Add(id);
            }
        }
        catch (Exception erro)
        {
            await saida.WriteLineAsync($"Não foi possível ler as referências no banco ({erro.GetType().Name}).");
            return 1;
        }

        FileInfo[] candidatos;
        try
        {
            var limite = DateTime.UtcNow.AddHours(-24);
            var pasta = new DirectoryInfo(imagens.Pasta);
            if (pasta.Exists && pasta.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                await saida.WriteLineAsync("A pasta de imagens é um link ou ponto de montagem.");
                return 1;
            }

            candidatos = pasta.EnumerateFiles("*.jpg")
                .Where(arquivo => EhCandidato(arquivo, limite, referenciadas))
                .OrderBy(arquivo => arquivo.Name, StringComparer.Ordinal)
                .ToArray();
        }
        catch (DirectoryNotFoundException)
        {
            candidatos = [];
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
        {
            await saida.WriteLineAsync($"Não foi possível listar os arquivos ({erro.GetType().Name}).");
            return 1;
        }

        var falhas = 0;
        foreach (var arquivo in candidatos)
        {
            if (!aplicar)
            {
                await saida.WriteLineAsync($"Candidato {arquivo.Name}");
                continue;
            }

            try
            {
                arquivo.Delete();
                await saida.WriteLineAsync($"Removido {arquivo.Name}");
            }
            catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
            {
                falhas++;
                await saida.WriteLineAsync($"Falha ao remover {arquivo.Name} ({erro.GetType().Name}).");
            }
        }

        await saida.WriteLineAsync($"Candidatos: {candidatos.Length}. Falhas: {falhas}.");
        return falhas == 0 ? 0 : 1;
    }

    private static bool EhCandidato(FileInfo arquivo, DateTime limite, HashSet<Guid> referenciadas) =>
        Guid.TryParseExact(Path.GetFileNameWithoutExtension(arquivo.Name), "N", out var id) &&
        string.Equals(arquivo.Name, $"{id:N}.jpg", StringComparison.Ordinal) &&
        !arquivo.Attributes.HasFlag(FileAttributes.ReparsePoint) &&
        arquivo.LastWriteTimeUtc <= limite &&
        !referenciadas.Contains(id);
}
