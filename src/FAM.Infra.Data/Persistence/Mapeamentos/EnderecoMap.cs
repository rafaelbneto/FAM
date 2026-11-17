using FAM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FAM.Infra.Data.Persistence.Mapeamentos;

internal sealed class EnderecoMap : IEntityTypeConfiguration<Endereco>
{
    public void Configure(EntityTypeBuilder<Endereco> endereco)
    {
        endereco.ToTable("Endereco");
        endereco.Property(x => x.Cep).HasMaxLength(8).IsUnicode(false);
        endereco.Property(x => x.Logradouro).HasMaxLength(200);
        endereco.Property(x => x.Numero).HasMaxLength(20);
        endereco.Property(x => x.Complemento).HasMaxLength(100);
        endereco.Property(x => x.Bairro).HasMaxLength(100);
        endereco.Property(x => x.Cidade).HasMaxLength(100);
        endereco.Property(x => x.Uf).HasMaxLength(2).IsUnicode(false);
    }
}
