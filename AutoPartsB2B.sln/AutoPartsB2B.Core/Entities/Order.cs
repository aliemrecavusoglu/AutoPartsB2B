using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AutoPartsB2B.Core.Entities
{
    public static class OrderStatus
    {
        public const string Pending = "Pending";    // Sipariş beklemede
        public const string Preparing = "Preparing";    // Sipariş hazırlanıyor
        public const string Shipped = "Shipped";    // Sipariş kargoya verildi
        public const string Cancelled = "Cancelled";    // Sipariş iptal edildi
    }

    public class Order
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User User { get; set; } = null!;
        public DateTime OrderDate { get; set; } = DateTime.UtcNow;
        public decimal SubTotal { get; set; }   // iskontosuz toplam
        public decimal DiscountRate { get; set; }   // sipariş anındaki oran
        public decimal DiscountAmount { get; set; }
        public decimal TotalAmount { get; set; }    //net ödenecek
        public string Status { get; set; } = OrderStatus.Pending;
        public List<OrderItem> OrderItems { get; set; } = new();
    }
}
