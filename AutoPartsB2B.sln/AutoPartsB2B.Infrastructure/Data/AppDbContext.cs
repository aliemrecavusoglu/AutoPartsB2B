using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AutoPartsB2B.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoPartsB2B.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.Properties<DateTime>()
                .HaveConversion<UtcDateTimeConverter>();
        }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // SQLite uyumluluğu için ondalıklı sayıları (decimal) double'a çeviriyoruz
            modelBuilder.Entity<Product>().Property(p => p.Price).HasConversion<double>();
            modelBuilder.Entity<Order>().Property(o => o.TotalAmount).HasConversion<double>();
            modelBuilder.Entity<Order>().Property(o => o.SubTotal).HasConversion<double>();
            modelBuilder.Entity<Order>().Property(o => o.DiscountAmount).HasConversion<double>();
            modelBuilder.Entity<Order>().Property(o => o.DiscountRate).HasConversion<double>();
            modelBuilder.Entity<OrderItem>().Property(oi => oi.UnitPrice).HasConversion<double>();
            modelBuilder.Entity<User>().Property(u => u.DiscountRate).HasConversion<double>();

            // Aynı bayi kodu iki kez olamaz (iki eşzamanlı kayıt isteğinde bile veritabanı engeller)
            modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();
            // Parça koduna göre arama hızlansın
            modelBuilder.Entity<Product>().HasIndex(p => p.OemCode);

            // Test ürünleri 
            modelBuilder.Entity<Product>().HasData(
                new Product { Id = 1, Name = "Toyota Corolla 1.6 Yağ Filtresi", Category = "Filtreler", Brand = "Toyota", OemCode = "TYT-OF-0001", StockQuantity = 500, Price = 180.50m },
                new Product { Id = 2, Name = "Hyundai Bayon 1.4 MPI Hava Filtresi", Category = "Filtreler", Brand = "Hyundai", OemCode = "HYU-AF-0002", StockQuantity = 350, Price = 245.00m },
                new Product { Id = 3, Name = "Castrol Edge 5W-30 Motor Yağı 4L", Category = "Motor Yağları", Brand = "Castrol", OemCode = "CAS-EG-0003", StockQuantity = 200, Price = 1850.00m },
                new Product { Id = 4, Name = "Varta 72Ah Start-Stop Akü (AGM)", Category = "Elektrik", Brand = "Varta", OemCode = "VRT-AG-0004", StockQuantity = 30, Price = 4200.00m }
            );
        }
    }
}