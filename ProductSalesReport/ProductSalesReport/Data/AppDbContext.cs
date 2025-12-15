using Microsoft.EntityFrameworkCore;
using ProductSalesReport.Models;

namespace ProductSalesReport.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<Product> Products { get; set; }
        public DbSet<Store> Stores { get; set; }
        public DbSet<ProductSale> ProductSales { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ProductSale primary key
            modelBuilder.Entity<ProductSale>()
                .HasKey(ps => ps.ProductId);

            // Relationships
            modelBuilder.Entity<ProductSale>()
                .HasOne(ps => ps.Product)
                .WithMany(p => p.ProductSales)
                .HasForeignKey(ps => ps.ProductId);

            modelBuilder.Entity<ProductSale>()
                .HasOne(ps => ps.Store)
                .WithMany(s => s.ProductSales)
                .HasForeignKey(ps => ps.StoreId);
        }
    }
}
