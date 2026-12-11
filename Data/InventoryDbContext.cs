using Microsoft.EntityFrameworkCore;
using InventoryMvcApp.Models;

namespace InventoryMvcApp.Data;

public class InventoryDbContext : DbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options)
        : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Equipment> Equipments => Set<Equipment>();
    public DbSet<Borrower> Borrowers => Set<Borrower>();
    public DbSet<BorrowRecord> BorrowRecords => Set<BorrowRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Asset tags and borrower ID numbers must be unique in the database
        modelBuilder.Entity<Equipment>()
            .HasIndex(e => e.AssetTag)
            .IsUnique();

        modelBuilder.Entity<Borrower>()
            .HasIndex(b => b.IdNumber)
            .IsUnique();
    }
}