using Microsoft.EntityFrameworkCore;
using MoneySmart.Budgets.Api.Entities;

namespace MoneySmart.Budgets.Api.Data;

public class BudgetsDbContext(DbContextOptions<BudgetsDbContext> options) : DbContext(options)
{
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<BudgetItem> BudgetItems => Set<BudgetItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Budget>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => new { e.UserId, e.Month, e.Year });
            entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
            entity.Property(e => e.TotalLimit).HasPrecision(18, 2);
        });

        modelBuilder.Entity<BudgetItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Limit).HasPrecision(18, 2);
            entity.Property(e => e.Spent).HasPrecision(18, 2);
            entity.HasOne(e => e.Budget)
                .WithMany(b => b.Items)
                .HasForeignKey(e => e.BudgetId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
