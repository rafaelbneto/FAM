using FAM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FAM.Infra.Data.Persistence.Mapeamentos;

internal sealed class ProdutoMap : IEntityTypeConfiguration<Produto>
{
    public void Configure(EntityTypeBuilder<Produto> produto)
    {
        produto.ToTable("Produto", tabela =>
            tabela.HasCheckConstraint("CK_Produto_Preco", "[Preco] BETWEEN 0.01 AND 999999.99"));
        produto.Property(x => x.Nome).HasMaxLength(150);
        produto.Property(x => x.Descricao).HasMaxLength(3000);
        produto.Property(x => x.Preco).HasPrecision(8, 2);
        produto.Property(x => x.Versao).IsRowVersion();
        produto.HasOne(x => x.Loja).WithMany().HasForeignKey(x => x.LojaId).OnDelete(DeleteBehavior.Cascade);
        produto.HasMany(x => x.Fotos).WithOne().HasForeignKey(x => x.ProdutoId).OnDelete(DeleteBehavior.Cascade);
        produto.HasIndex(x => new { x.Publicado, x.Nome });
        produto.Ignore(x => x.Suspenso);
        produto.Navigation(x => x.Fotos).HasField("fotos").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
