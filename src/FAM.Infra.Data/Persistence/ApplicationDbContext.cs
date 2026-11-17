using Microsoft.EntityFrameworkCore;

namespace FAM.Infra.Data.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
}
