using FAM.Domain.Entities;

namespace FAM.Application.Lojas;

public interface ILojaRepository
{
    Task<Loja?> BuscarDoProprietarioAsync(string usuarioId, CancellationToken cancellationToken);
    Task<bool> ExisteDoProprietarioAsync(string usuarioId, CancellationToken cancellationToken);
    Task<LojaPublica?> BuscarPublicaAsync(string slug, CancellationToken cancellationToken);
    void Adicionar(Loja loja);
    Task<IReadOnlyList<Guid>?> RemoverAsync(Loja loja, CancellationToken cancellationToken);
    void MarcarEdicao(Loja loja);
    Task<string?> BuscarChaveFotoAsync(Guid id, CancellationToken cancellationToken);
    Task<ResultadoLoja> SalvarAsync(CancellationToken cancellationToken);
}

public enum ResultadoLoja
{
    Sucesso,
    NaoEncontrada,
    LojaExistente,
    SlugEmUso,
    DadosInvalidos,
    AlteracaoConcorrente
}
