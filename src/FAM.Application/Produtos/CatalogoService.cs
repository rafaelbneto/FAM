using System.Globalization;
using FAM.Application.Imagens;
using FAM.Domain.Entities;

namespace FAM.Application.Produtos;

public sealed class CatalogoService(ICatalogoRepository repositorio, IArquivoImagens imagens)
{
    public Task<Vitrine> BuscarVitrineAsync(FiltrosCatalogo filtros, CancellationToken ct) =>
        repositorio.BuscarVitrineAsync(filtros, ct);

    public Task<IReadOnlyList<CardProduto>> ListarDoVendedorAsync(Guid lojaId, bool somentePublicados, CancellationToken ct) =>
        repositorio.ListarDoVendedorAsync(lojaId, somentePublicados, ct);

    public Task<DetalheProduto?> BuscarDetalheAsync(Guid id, CancellationToken ct) =>
        repositorio.BuscarDetalheAsync(id, ct);

    public async Task<Stream?> AbrirFotoAsync(Guid id, string? usuarioId, CancellationToken ct) =>
        await repositorio.PodeVerFotoAsync(id, usuarioId, ct) ? imagens.Abrir(id) : null;

    public async Task<ProdutoEmEdicao?> BuscarEdicaoAsync(Guid id, string usuarioId, CancellationToken ct)
    {
        var produto = await repositorio.BuscarDoProprietarioAsync(id, usuarioId, ct);
        if (produto is null)
            return null;

        return new(produto.Id, new DadosProduto
        {
            Nome = produto.Nome,
            Descricao = produto.Descricao,
            Categoria = produto.Categoria,
            Preco = produto.Preco.ToString("0.00", CultureInfo.GetCultureInfo("pt-BR")),
            Disponibilidade = produto.Disponibilidade,
            Personalizavel = produto.Personalizavel
        }, produto.Fotos.OrderBy(foto => foto.Ordem).Select(foto => foto.Id).ToArray(),
            Convert.ToBase64String(produto.Versao));
    }

    public async Task<ResultadoProduto> SalvarAsync(Guid? id, string usuarioId, DadosProduto dados,
        IReadOnlyList<string> ordemFotos, IReadOnlyList<Func<Stream>> novasFotos, string? versao, CancellationToken ct)
    {
        Produto produto;
        if (id is { } produtoId)
        {
            var existente = await repositorio.BuscarDoProprietarioAsync(produtoId, usuarioId, ct);
            if (existente is null)
                return ResultadoProduto.NaoEncontrado;
            if (Convert.ToBase64String(existente.Versao) != versao)
                return ResultadoProduto.Conflito;

            produto = existente;
            repositorio.MarcarEdicao(produto, existente.Versao);
        }
        else
        {
            var lojaId = await repositorio.BuscarLojaIdAsync(usuarioId, ct);
            if (lojaId is null)
                return ResultadoProduto.NaoEncontrado;

            produto = new Produto(lojaId.Value);
            repositorio.Adicionar(produto);
        }

        var fotosAtuais = produto.Fotos.ToDictionary(foto => foto.Id.ToString("N"));
        var novasChaves = Enumerable.Range(0, novasFotos.Count).Select(indice => $"nova-{indice}").ToArray();
        var chavesPermitidas = fotosAtuais.Keys.Concat(novasChaves).ToHashSet(StringComparer.Ordinal);
        if (ordemFotos.Count is < 1 or > 5 || ordemFotos.Distinct(StringComparer.Ordinal).Count() != ordemFotos.Count ||
            ordemFotos.Any(chave => !chavesPermitidas.Contains(chave)) ||
            novasChaves.Any(chave => !ordemFotos.Contains(chave, StringComparer.Ordinal)))
            return ResultadoProduto.FotosInvalidas;

        var salvas = new Dictionary<string, Guid>();
        var removidas = fotosAtuais.Where(foto => !ordemFotos.Contains(foto.Key, StringComparer.Ordinal)).ToArray();
        var confirmado = false;
        try
        {
            for (var i = 0; i < novasFotos.Count; i++)
            {
                await using var arquivo = novasFotos[i]();
                salvas.Add(novasChaves[i], await imagens.SalvarAsync(arquivo, ct));
            }

            produto.Atualizar(dados.Nome, dados.Descricao, dados.Categoria!.Value, dados.PrecoValidado()!.Value,
                dados.Disponibilidade!.Value, dados.Personalizavel);
            foreach (var removida in removidas)
                produto.Fotos.Remove(removida.Value);
            for (var i = 0; i < ordemFotos.Count; i++)
            {
                var chave = ordemFotos[i];
                if (fotosAtuais.TryGetValue(chave, out var foto))
                    foto.Ordenar(i);
                else
                    produto.Fotos.Add(new FotoProduto(salvas[chave], i));
            }

            ct.ThrowIfCancellationRequested();
            confirmado = await repositorio.SalvarAsync(CancellationToken.None);
            if (!confirmado)
                return ResultadoProduto.Conflito;

            foreach (var removida in removidas)
                imagens.Excluir(removida.Value.Id);
            return ResultadoProduto.Sucesso;
        }
        finally
        {
            if (!confirmado)
                foreach (var foto in salvas.Values)
                    imagens.Excluir(foto);
        }
    }

    public async Task<ResultadoProduto> MudarPublicacaoAsync(Guid id, string usuarioId, bool publicado, CancellationToken ct)
    {
        var produto = await repositorio.BuscarDoProprietarioAsync(id, usuarioId, ct);
        if (produto is null)
            return ResultadoProduto.NaoEncontrado;

        produto.DefinirPublicacao(publicado);
        return await repositorio.SalvarAsync(ct) ? ResultadoProduto.Sucesso : ResultadoProduto.Conflito;
    }

    public async Task<ResultadoProduto> ExcluirAsync(Guid id, string usuarioId, CancellationToken ct)
    {
        var produto = await repositorio.BuscarDoProprietarioAsync(id, usuarioId, ct);
        if (produto is null)
            return ResultadoProduto.NaoEncontrado;

        var fotos = produto.Fotos.Select(foto => foto.Id).ToArray();
        repositorio.Remover(produto);
        ct.ThrowIfCancellationRequested();
        if (!await repositorio.SalvarAsync(CancellationToken.None))
            return ResultadoProduto.Conflito;

        foreach (var foto in fotos)
            imagens.Excluir(foto);
        return ResultadoProduto.Sucesso;
    }
}

public enum ResultadoProduto { Sucesso, NaoEncontrado, Conflito, FotosInvalidas }
