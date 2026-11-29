using AutoPartsB2B.Core.DTOs;
using AutoPartsB2B.Core.Entities;
using AutoPartsB2B.Core.Exceptions;
using AutoPartsB2B.Core.Interfaces;
using AutoPartsB2B.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AutoPartsB2B.Infrastructure.Services
{
    public class OrderService : IOrderService
    {
        private readonly AppDbContext _db;

        public OrderService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<PlaceOrderResult> PlaceOrderAsync(int userId, IEnumerable<CartItemDto> items)
        {
            // 1) Aynı ürünü tek satırda birleştir
            var lines = items
                .GroupBy(i => i.ProductId)
                .Select(g => new { ProductId = g.Key, Quantity = g.Sum(x => x.Quantity) })
                .ToList();

            var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId)
                ?? throw new BusinessException("Kullanıcı bulunamadı.", 401);

            var ids = lines.Select(l => l.ProductId).ToList();
            var products = await _db.Products.AsNoTracking()
                .Where(p => ids.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            // Hata olursa tüm değişiklikler geri alınır
            await using var tx = await _db.Database.BeginTransactionAsync();

            var order = new Order { UserId = userId, DiscountRate = user.DiscountRate };

            foreach (var line in lines)
            {
                if (!products.TryGetValue(line.ProductId, out var product))
                    throw new BusinessException($"Ürün bulunamadı (ID: {line.ProductId}).", 404);

                var qty = line.Quantity;

                // 2) Atomik stok düşümü: stok yetersizse hiçbir satır etkilenmez
                var affected = await _db.Products
                    .Where(p => p.Id == product.Id && p.StockQuantity >= qty)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity - qty));

                if (affected == 0)
                    throw new BusinessException($"{product.Name} için yeterli stok yok.");

                order.OrderItems.Add(new OrderItem
                {
                    ProductId = product.Id,
                    Quantity = qty,
                    UnitPrice = product.Price // fiyat her zaman veritabanından
                });
            }

            // 3) Tutarlar sunucuda hesaplanır
            order.SubTotal = order.OrderItems.Sum(i => i.UnitPrice * i.Quantity);
            order.DiscountAmount = Math.Round(order.SubTotal * order.DiscountRate, 2, MidpointRounding.AwayFromZero);
            order.TotalAmount = order.SubTotal - order.DiscountAmount;

            _db.Orders.Add(order);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            var stocks = await _db.Products.AsNoTracking()
                .Where(p => ids.Contains(p.Id))
                .Select(p => new StockChange(p.Id, p.StockQuantity))
                .ToListAsync();

            return new PlaceOrderResult(order.Id, order.SubTotal, order.DiscountAmount, order.TotalAmount, stocks);
        }
    }
}
