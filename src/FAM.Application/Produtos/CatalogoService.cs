using FAM.Application.Imagens;
using FAM.Domain.Entities;

namespace FAM.Application.Produtos;

public sealed class CatalogoService(ICatalogoRepository repositorio, IArquivoImagens imagens)
{
    public Task<Vitrine> BuscarVitrineAsync(FiltrosCatalogo filtros, CancellationToken ct) =>
        repositorio.BuscarVitrineAsync(filtros, ct);

    public Task<IReadOnlyList<CardProduto>> ListarPublicadosDoVendedorAsync(Guid lojaId, CancellationToken ct) =>
        repositorio.ListarPublicadosDoVendedorAsync(lojaId, ct);

    public Task<DetalheProduto?> BuscarDetalheAsync(Guid id, CancellationToken ct) =>
        repositorio.BuscarDetalheAsync(id, ct);

    public async Task<Stream?> AbrirFotoAsync(Guid id, string? usuarioId, CancellationToken ct) =>
        await repositorio.PodeVerFotoAsync(id, usuarioId, ct) ? imagens.Abrir(id) : null;

    public async Task<ProdutoEmEdicao?> BuscarEdicaoAsync(Guid id, string usuarioId, CancellationToken ct)
    {
        var produto = await repositorio.BuscarDoProprietarioAsync(id, usuarioId, ct);
        if (produto is null)
            return null;

        return new(produto.Id, new DadosProduto(produto.Nome, produto.Descricao, produto.Categoria, produto.Preco,
            produto.Disponibilidade, produto.Personalizavel),
            produto.Fotos.OrderBy(foto => foto.Ordem).Select(foto => foto.Id).ToArray(),
            Convert.ToBase64String(produto.Versao));
    }

    public Task<IReadOnlyList<ProdutoNoPainel>> ListarParaPainelAsync(Guid lojaId, CancellationToken ct) =>
        repositorio.ListarParaPainelAsync(lojaId, ct);

    public async Task<ResultadoProduto> SalvarAsync(Guid? id, string usuarioId, SalvarProduto comando, CancellationToken ct)
    {
        var (dados, ordemFotos, novasFotos, versao) = comando;
        if (!Produto.DadosValidos(dados.Nome, dados.Descricao, dados.Categoria, dados.Preco, dados.Disponibilidade))
            return ResultadoProduto.DadosInvalidos;

        Produto produto;
        if (id is { } produtoId)
        {
            var existente = await repositorio.BuscarDoProprietarioAsync(produtoId, usuarioId, ct);
            if (existente is null)
                return ResultadoProduto.NaoEncontrado;
            if (Convert.ToBase64String(existente.Versao) != versao)
                return ResultadoProduto.Conflito;

            produto = existente;
        }
        else
        {
            var lojaId = await repositorio.BuscarLojaIdAsync(usuarioId, ct);
            if (lojaId is null)
                return ResultadoProduto.NaoEncontrado;

            produto = new Produto(lojaId.Value);
        }

        var fotosAtuais = produto.Fotos.Select(foto => foto.Id).ToHashSet();
        var mantidas = ordemFotos.OfType<ReferenciaFoto.Existente>().Select(foto => foto.Id).ToArray();
        var novas = ordemFotos.OfType<ReferenciaFoto.Nova>().Select(foto => foto.Indice).ToArray();
        if (ordemFotos.Count is < 1 or > 5 || mantidas.Length + novas.Length != ordemFotos.Count ||
            mantidas.Distinct().Count() != mantidas.Length || !mantidas.All(fotosAtuais.Contains) ||
            !novas.Order().SequenceEqual(Enumerable.Range(0, novasFotos.Count)))
            return ResultadoProduto.FotosInvalidas;

        var salvas = new List<Guid>(novasFotos.Count);
        var removidas = fotosAtuais.Except(mantidas).ToArray();
        var confirmado = false;
        try
        {
            for (var i = 0; i < novasFotos.Count; i++)
            {
                await using var arquivo = novasFotos[i]();
                salvas.Add(await imagens.SalvarAsync(arquivo, ct));
            }

            produto.Atualizar(dados.Nome, dados.Descricao, dados.Categoria, dados.Preco,
                dados.Disponibilidade, dados.Personalizavel);
            produto.DefinirGaleria(ordemFotos.Select(foto => foto is ReferenciaFoto.Existente atual
                ? atual.Id : salvas[((ReferenciaFoto.Nova)foto).Indice]).ToArray());

            if (id.HasValue)
                repositorio.MarcarEdicao(produto, produto.Versao);
            else
                repositorio.Adicionar(produto);

            ct.ThrowIfCancellationRequested();
            confirmado = await repositorio.SalvarAsync(CancellationToken.None);
            if (!confirmado)
                return ResultadoProduto.Conflito;

            foreach (var removida in removidas)
                imagens.Excluir(removida);
            return ResultadoProduto.Sucesso;
        }
        finally
        {
            if (!confirmado)
                foreach (var foto in salvas)
                    imagens.Excluir(foto);
        }
    }

    public async Task<ResultadoProduto> MudarPublicacaoAsync(Guid id, string usuarioId, bool publicado, string versao, CancellationToken ct)
    {
        var produto = await repositorio.BuscarDoProprietarioAsync(id, usuarioId, ct);
        if (produto is null)
            return ResultadoProduto.NaoEncontrado;

        if (Convert.ToBase64String(produto.Versao) != versao)
            return ResultadoProduto.Conflito;
        if (publicado && produto.Suspenso)
            return ResultadoProduto.Suspenso;

        repositorio.MarcarEdicao(produto, produto.Versao);
        produto.DefinirPublicacao(publicado);
        return await repositorio.SalvarAsync(ct) ? ResultadoProduto.Sucesso : ResultadoProduto.Conflito;
    }

    public async Task<ResultadoProduto> ExcluirAsync(Guid id, string usuarioId, string versao, CancellationToken ct)
    {
        var produto = await repositorio.BuscarDoProprietarioAsync(id, usuarioId, ct);
        if (produto is null)
            return ResultadoProduto.NaoEncontrado;

        if (Convert.ToBase64String(produto.Versao) != versao)
            return ResultadoProduto.Conflito;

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

public enum ResultadoProduto { Sucesso, NaoEncontrado, Conflito, FotosInvalidas, DadosInvalidos, Suspenso }
