namespace FAM.Application.Imagens;

public interface IArquivoImagens
{
    Task<Guid> SalvarAsync(Stream imagem, CancellationToken cancellationToken);
    Stream? Abrir(Guid id);
    void Excluir(Guid id);
}

public sealed class ImagemInvalidaException(string mensagem) : Exception(mensagem);
