using Microsoft.EntityFrameworkCore;

namespace Stewardship;

public class StewardshipDbContext (DbContextOptions<StewardshipDbContext> options): DbContext(options)
{
    public DbSet<Church> Churches => Set<Church>();
    public DbSet<DemoBudget> DemoBudgets => Set<DemoBudget>();
    public DbSet<DemoExpense> DemoExpenses => Set<DemoExpense>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<DemoBudget>().HasOne<Church>().WithMany()
            .HasForeignKey(b => b.ChurchId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<DemoExpense>().Property(e => e.Status).HasConversion<string>().HasMaxLength(16);
        model.Entity<DemoExpense>().HasIndex(e => new { e.DemoBudgetId, e.Status });
    }
}
