using FAM.Domain.Entities;

namespace FAM.Application.Produtos;

public interface ICatalogoRepository
{
    Task<Vitrine> BuscarVitrineAsync(FiltrosCatalogo filtros, CancellationToken ct);
    Task<IReadOnlyList<CardProduto>> ListarPublicadosDoVendedorAsync(Guid lojaId, CancellationToken ct);
    Task<IReadOnlyList<ProdutoNoPainel>> ListarParaPainelAsync(Guid lojaId, CancellationToken ct);
    Task<DetalheProduto?> BuscarDetalheAsync(Guid id, CancellationToken ct);
    Task<Produto?> BuscarDoProprietarioAsync(Guid id, string usuarioId, CancellationToken ct);
    Task<Guid?> BuscarLojaIdAsync(string usuarioId, CancellationToken ct);
    Task<bool> PodeVerFotoAsync(Guid id, string? usuarioId, CancellationToken ct);
    void Adicionar(Produto produto);
    void Remover(Produto produto);
    void MarcarEdicao(Produto produto, byte[] versao);
    Task<bool> SalvarAsync(CancellationToken ct);
}
