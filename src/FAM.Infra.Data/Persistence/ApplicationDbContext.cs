using FAM.Domain.Entities;
using FAM.Infra.Data.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FAM.Infra.Data.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Loja> Lojas => Set<Loja>();
    public DbSet<Endereco> Enderecos => Set<Endereco>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(usuario =>
        {
            usuario.Property(x => x.Nome).HasMaxLength(150);
            usuario.Property(x => x.Cpf).HasMaxLength(11).IsUnicode(false);
            usuario.Property(x => x.Cnpj).HasMaxLength(14).IsUnicode(false);
            usuario.Property(x => x.Email).IsRequired();
            usuario.Property(x => x.NormalizedEmail).IsRequired();
            usuario.HasIndex(x => x.NormalizedEmail).IsUnique();
        });

        builder.Entity<Loja>(loja =>
        {
            loja.ToTable("Loja");
            loja.Property(x => x.NomeFantasia).HasMaxLength(150);
            loja.Property(x => x.Slug).HasMaxLength(150);
            loja.Property(x => x.Apresentacao).HasMaxLength(1000);
            loja.Property(x => x.FotoChave).HasMaxLength(255);
            loja.Property(x => x.WhatsApp).HasMaxLength(30);
            loja.Property(x => x.Instagram).HasMaxLength(255);
            loja.Property(x => x.EmailPublico).HasMaxLength(256);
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
        });

        builder.Entity<Endereco>(endereco =>
        {
            endereco.ToTable("Endereco");
            endereco.Property(x => x.Cep).HasMaxLength(8).IsUnicode(false);
            endereco.Property(x => x.Logradouro).HasMaxLength(200);
            endereco.Property(x => x.Numero).HasMaxLength(20);
            endereco.Property(x => x.Complemento).HasMaxLength(100);
            endereco.Property(x => x.Bairro).HasMaxLength(100);
            endereco.Property(x => x.Cidade).HasMaxLength(100);
            endereco.Property(x => x.Uf).HasMaxLength(2).IsUnicode(false);
        });
    }
}
