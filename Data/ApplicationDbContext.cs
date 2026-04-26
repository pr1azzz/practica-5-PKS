using Microsoft.EntityFrameworkCore;
using ProductionManager.Models;

namespace ProductionManager.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }
        
        public DbSet<Product> Products { get; set; }
        public DbSet<ProductionLine> ProductionLines { get; set; }
        public DbSet<Material> Materials { get; set; }
        public DbSet<ProductMaterial> ProductMaterials { get; set; }
        public DbSet<WorkOrder> WorkOrders { get; set; }
        
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Композитный ключ для ProductMaterial
            modelBuilder.Entity<ProductMaterial>()
                .HasKey(pm => new { pm.ProductId, pm.MaterialId });
            
            // Связь Product - ProductMaterial
            modelBuilder.Entity<ProductMaterial>()
                .HasOne(pm => pm.Product)
                .WithMany(p => p.ProductMaterials)
                .HasForeignKey(pm => pm.ProductId);
            
            // Связь Material - ProductMaterial
            modelBuilder.Entity<ProductMaterial>()
                .HasOne(pm => pm.Material)
                .WithMany(m => m.ProductMaterials)
                .HasForeignKey(pm => pm.MaterialId);
            
            // Связь WorkOrder - ProductionLine
            modelBuilder.Entity<WorkOrder>()
                .HasOne(wo => wo.ProductionLine)
                .WithMany(pl => pl.WorkOrders)
                .HasForeignKey(wo => wo.ProductionLineId);
            
            // Настройка точности для decimal
            modelBuilder.Entity<Material>()
                .Property(m => m.Quantity)
                .HasPrecision(18, 2);
            
            modelBuilder.Entity<Material>()
                .Property(m => m.MinimalStock)
                .HasPrecision(18, 2);
            
            modelBuilder.Entity<ProductMaterial>()
                .Property(pm => pm.QuantityNeeded)
                .HasPrecision(18, 2);
        }
    }
}