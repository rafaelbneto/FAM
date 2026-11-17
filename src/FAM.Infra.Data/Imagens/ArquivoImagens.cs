using FAM.Application.Imagens;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SkiaSharp;

namespace FAM.Infra.Data.Imagens;

public sealed class ArquivoImagens : IArquivoImagens
{
    public const int LimiteBytes = 5 * 1024 * 1024;
    private const int LimiteDimensao = 1200;
    private readonly string pasta;
    private readonly ILogger<ArquivoImagens> logger;

    public ArquivoImagens(IConfiguration configuracao, IHostEnvironment ambiente, ILogger<ArquivoImagens> logger)
    {
        this.logger = logger;
        pasta = Path.GetFullPath(configuracao["Imagens:Pasta"] ?? "App_Data/imagens", ambiente.ContentRootPath);
        var raizPublica = (ambiente as Microsoft.AspNetCore.Hosting.IWebHostEnvironment)?.WebRootPath ??
            Path.Combine(ambiente.ContentRootPath, "wwwroot");
        var relativo = Path.GetRelativePath(raizPublica, pasta);
        if (!Path.IsPathRooted(relativo) && relativo != ".." && !relativo.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            throw new InvalidOperationException("Configure Imagens:Pasta fora da raiz pública.");
    }

    internal string Pasta => pasta;

    public async Task<Guid> SalvarAsync(Stream imagem, CancellationToken cancellationToken)
    {
        using var dados = new MemoryStream();
        var buffer = new byte[81920];
        int lidos;
        while ((lidos = await imagem.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (dados.Length + lidos > LimiteBytes)
                throw new ImagemInvalidaException("Cada foto deve ter no máximo 5 MB.");
            dados.Write(buffer, 0, lidos);
        }

        using var dadosSkia = SKData.CreateCopy(dados.GetBuffer().AsSpan(0, (int)dados.Length));
        using var codec = SKCodec.Create(dadosSkia);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png) ||
            (long)codec.Info.Width * codec.Info.Height > 32_000_000 ||
            codec.Info.Width > 12_000 || codec.Info.Height > 12_000)
            throw new ImagemInvalidaException("Envie uma foto JPG ou PNG válida de até 32 megapixels.");

        using var bitmap = new SKBitmap(codec.Info.Width, codec.Info.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success)
            throw new ImagemInvalidaException("Não foi possível abrir a foto. Envie outro arquivo.");

        var escala = Math.Min(1d, (double)LimiteDimensao / Math.Max(bitmap.Width, bitmap.Height));
        var largura = Math.Max(1, (int)Math.Round(bitmap.Width * escala));
        var altura = Math.Max(1, (int)Math.Round(bitmap.Height * escala));
        var origem = codec.EncodedOrigin;
        var trocaEixos = origem is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or
            SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        using var resultado = new SKBitmap(trocaEixos ? altura : largura, trocaEixos ? largura : altura,
            SKColorType.Bgra8888, SKAlphaType.Opaque);
        using var canvas = new SKCanvas(resultado);
        canvas.Clear(SKColors.White);
        var orientacao = Orientar(origem, largura, altura);
        canvas.Concat(in orientacao);
        canvas.DrawBitmap(bitmap, new SKRect(0, 0, largura, altura), new SKSamplingOptions(SKFilterMode.Linear));
        using var codificada = resultado.Encode(SKEncodedImageFormat.Jpeg, 88)
            ?? throw new ImagemInvalidaException("Não foi possível preparar a foto.");

        Directory.CreateDirectory(pasta);
        var id = Guid.NewGuid();
        try
        {
            await using var arquivo = new FileStream(Caminho(id), FileMode.CreateNew, FileAccess.Write, FileShare.None);
            using var conteudo = codificada.AsStream();
            await conteudo.CopyToAsync(arquivo, cancellationToken);
            return id;
        }
        catch
        {
            Excluir(id);
            throw;
        }
    }

    public Stream? Abrir(Guid id)
    {
        try
        {
            return File.OpenRead(Caminho(id));
        }
        catch (IOException e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    public void Excluir(Guid id)
    {
        try
        {
            File.Delete(Caminho(id));
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(erro, "Não foi possível remover a imagem {ImagemId}.", id);
        }
    }

    private string Caminho(Guid id) => Path.Combine(pasta, $"{id:N}.jpg");

    private static SKMatrix Orientar(SKEncodedOrigin origem, int largura, int altura) => origem switch
    {
        SKEncodedOrigin.TopRight => new(-1, 0, largura, 0, 1, 0, 0, 0, 1),
        SKEncodedOrigin.BottomRight => new(-1, 0, largura, 0, -1, altura, 0, 0, 1),
        SKEncodedOrigin.BottomLeft => new(1, 0, 0, 0, -1, altura, 0, 0, 1),
        SKEncodedOrigin.LeftTop => new(0, 1, 0, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightTop => new(0, -1, altura, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightBottom => new(0, -1, altura, -1, 0, largura, 0, 0, 1),
        SKEncodedOrigin.LeftBottom => new(0, 1, 0, -1, 0, largura, 0, 0, 1),
        _ => SKMatrix.Identity
    };
}
