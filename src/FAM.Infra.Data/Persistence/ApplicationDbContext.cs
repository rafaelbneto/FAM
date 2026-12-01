using FAM.Domain.Entities;
using FAM.Infra.Data.Identity;
using FAM.Infra.Data.Persistence.Mapeamentos;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FAM.Infra.Data.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Loja> Lojas => Set<Loja>();
    public DbSet<Endereco> Enderecos => Set<Endereco>();
    public DbSet<Produto> Produtos => Set<Produto>();
    public DbSet<Denuncia> Denuncias => Set<Denuncia>();
    public DbSet<Avaliacao> Avaliacoes => Set<Avaliacao>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfiguration(new ApplicationUserMap());
        builder.ApplyConfiguration(new LojaMap());
        builder.ApplyConfiguration(new ProdutoMap());
        builder.ApplyConfiguration(new FotoProdutoMap());
        builder.ApplyConfiguration(new EnderecoMap());
        builder.ApplyConfiguration(new DenunciaMap());
        builder.ApplyConfiguration(new AvaliacaoMap());
    }
}
