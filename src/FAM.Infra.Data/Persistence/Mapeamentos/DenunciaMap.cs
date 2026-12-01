using FAM.Domain.Entities;
using FAM.Infra.Data.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FAM.Infra.Data.Persistence.Mapeamentos;

internal sealed class DenunciaMap : IEntityTypeConfiguration<Denuncia>
{
    public void Configure(EntityTypeBuilder<Denuncia> denuncia)
    {
        denuncia.ToTable("Denuncia");
        denuncia.HasOne<Produto>().WithMany().HasForeignKey(x => x.ProdutoId).OnDelete(DeleteBehavior.Cascade);
        denuncia.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        denuncia.HasIndex(x => new { x.ProdutoId, x.UsuarioId }).IsUnique();
        denuncia.HasIndex(x => new { x.ProdutoId, x.CriadaEm });
    }
}

internal sealed class AvaliacaoMap : IEntityTypeConfiguration<Avaliacao>
{
    public void Configure(EntityTypeBuilder<Avaliacao> avaliacao)
    {
        avaliacao.ToTable("Avaliacao", tabela =>
            tabela.HasCheckConstraint("CK_Avaliacao_Nota", "[Nota] BETWEEN 1 AND 5"));
        avaliacao.HasOne<Produto>().WithMany().HasForeignKey(x => x.ProdutoId).OnDelete(DeleteBehavior.Cascade);
        avaliacao.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        avaliacao.HasIndex(x => new { x.ProdutoId, x.UsuarioId }).IsUnique();
    }
}
