using FAM.Infra.Data.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FAM.Infra.Data.Persistence.Mapeamentos;

internal sealed class ApplicationUserMap : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> usuario)
    {
        usuario.Property(x => x.Nome).HasMaxLength(150);
        usuario.Property(x => x.Cpf).HasMaxLength(11).IsUnicode(false);
        usuario.Property(x => x.Cnpj).HasMaxLength(14).IsUnicode(false);
        usuario.Property(x => x.Email).IsRequired();
        usuario.Property(x => x.NormalizedEmail).IsRequired();
        usuario.HasIndex(x => x.NormalizedEmail).IsUnique();
    }
}
