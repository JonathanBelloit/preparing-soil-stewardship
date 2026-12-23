using Microsoft.EntityFrameworkCore;

namespace Stewardship;

public class StewardshipDbContext (DbContextOptions<StewardshipDbContext> options): DbContext(options)
{
    public DbSet<Church> Churches => Set<Church>();
}