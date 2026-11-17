using FAM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FAM.Infra.Data.Persistence.Mapeamentos;

internal sealed class FotoProdutoMap : IEntityTypeConfiguration<FotoProduto>
{
    public void Configure(EntityTypeBuilder<FotoProduto> foto)
    {
        foto.ToTable("FotoProduto");
        foto.Property(x => x.Id).ValueGeneratedNever();
    }
}
