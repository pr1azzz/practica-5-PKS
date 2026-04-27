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
        public DbSet<WasteMaterial> WasteMaterials { get; set; }
        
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
            
            // Связь WorkOrder - Product
            modelBuilder.Entity<WorkOrder>()
                .HasOne(wo => wo.Product)
                .WithMany(p => p.WorkOrders)
                .HasForeignKey(wo => wo.ProductId);
            
            // Связь WorkOrder - ProductionLine
            modelBuilder.Entity<WorkOrder>()
                .HasOne(wo => wo.ProductionLine)
                .WithMany(pl => pl.WorkOrders)
                .HasForeignKey(wo => wo.ProductionLineId);
            
            // Связь ProductionLine - WorkOrder (текущий заказ)
            modelBuilder.Entity<ProductionLine>()
                .HasOne(pl => pl.CurrentWorkOrder)
                .WithMany()
                .HasForeignKey(pl => pl.CurrentWorkOrderId)
                .OnDelete(DeleteBehavior.SetNull);
            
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
            
            modelBuilder.Entity<WasteMaterial>()
                .Property(w => w.Quantity)
                .HasPrecision(18, 2);
            
            // Настройка для WasteMaterial
            modelBuilder.Entity<WasteMaterial>()
                .Property(w => w.CreatedAt)
                .HasDefaultValueSql("NOW()");
            
            // Индексы для оптимизации
            modelBuilder.Entity<WorkOrder>()
                .HasIndex(wo => wo.Status);
            
            modelBuilder.Entity<WorkOrder>()
                .HasIndex(wo => wo.ProductionLineId);
            
            modelBuilder.Entity<ProductionLine>()
                .HasIndex(pl => pl.Status);
            
            modelBuilder.Entity<WasteMaterial>()
                .HasIndex(w => w.CreatedAt);
        }
    }
}