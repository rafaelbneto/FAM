using FAM.Domain.Entities;
using FAM.Infra.Data.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FAM.Infra.Data.Persistence.Mapeamentos;

internal sealed class LojaMap : IEntityTypeConfiguration<Loja>
{
    public void Configure(EntityTypeBuilder<Loja> loja)
    {
        loja.ToTable("Loja");
        loja.Property(x => x.NomeFantasia).HasMaxLength(150);
        loja.Property(x => x.Slug).HasMaxLength(150);
        loja.Property(x => x.Apresentacao).HasMaxLength(1000);
        loja.Property(x => x.FotoChave).HasMaxLength(255);
        loja.Property(x => x.WhatsApp).HasMaxLength(30);
        loja.Property(x => x.Instagram).HasMaxLength(255);
        loja.Property(x => x.EmailPublico).HasMaxLength(256);
        loja.Property(x => x.Pinterest).HasMaxLength(30);
        loja.Property(x => x.Versao).IsRowVersion();
        loja.HasIndex(x => x.Slug).IsUnique();

        loja.HasOne<ApplicationUser>()
            .WithOne()
            .HasForeignKey<Loja>(x => x.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        loja.HasOne(x => x.Endereco)
            .WithOne()
            .HasForeignKey<Endereco>(x => x.LojaId)
            .OnDelete(DeleteBehavior.Cascade);
        loja.Navigation(x => x.Endereco).IsRequired();
    }
}
