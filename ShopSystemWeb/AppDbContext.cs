using Microsoft.EntityFrameworkCore;

namespace ShopSystemWeb
{
    public class AppDbContext : DbContext
    {
        public DbSet<Product> Products { get; set; }
        public DbSet<Manufacturer> Manufacturers { get; set; }
        public DbSet<Sale> Sales { get; set; }
        public DbSet<SaleItem> SaleItems { get; set; }
        public DbSet<Supply> Supplies { get; set; }
        public DbSet<SupplyItem> SupplyItems { get; set; }
        public DbSet<DiscrepancyAct> Acts { get; set; }
        public DbSet<User> Users { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            string projectRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\"));
            string dbPath = Path.Combine(projectRoot, "shop.db");
            optionsBuilder.UseSqlite($"Data Source={dbPath}");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Связь: один производитель → много товаров
            modelBuilder.Entity<Product>()
                .HasOne(p => p.Manufacturer)
                .WithMany()
                .HasForeignKey(p => p.ManufacturerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Связь: одна продажа → много позиций продажи
            modelBuilder.Entity<SaleItem>()
                .HasOne<Sale>()
                .WithMany(s => s.Items)
                .HasForeignKey("SaleId");

            // Связь: одна поставка → много позиций поставки
            modelBuilder.Entity<SupplyItem>()
                .HasOne<Supply>()
                .WithMany(s => s.Items)
                .HasForeignKey("SupplyId");
        }
    }
}