using AutoPartsB2B.Core.DTOs;
using AutoPartsB2B.Core.Entities;
using AutoPartsB2B.Core.Interfaces;
using AutoPartsB2B.Infrastructure.Data;
using AutoPartsB2B.WebAPI.Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Security.Claims;

namespace AutoPartsB2B.WebAPI.Controllers
{
    [Authorize] // Tüm endpointler için JWT
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IOrderService _orders;
        private readonly IHubContext<StockHub> _hubContext;

        public OrdersController(AppDbContext context, IOrderService orders, IHubContext<StockHub> hubContext)
        {
            _context = context;
            _orders = orders;
            _hubContext = hubContext;   
        }

        // Giriş yapan kullanıcının kimliği token'dan okunur
        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private static readonly TimeZoneInfo TurkeyTz = ResolveTurkeyTimeZone();

        private static TimeZoneInfo ResolveTurkeyTimeZone()
        {
            foreach (var id in new[] { "Europe/Istanbul", "Turkey Standard Time" })
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
                catch (TimeZoneNotFoundException) { }
            }
            // Hiçbiri bulunamazsa sabit UTC+3
            return TimeZoneInfo.CreateCustomTimeZone("TR", TimeSpan.FromHours(3), "TR", "TR");
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder([FromBody] OrderRequestDto request)
        {
            var result = await _orders.PlaceOrderAsync(CurrentUserId, request.Items);

            // Sipariş kesinleşti, diğer bayilerin ekranındaki stokları canlı güncelle
            foreach (var s in result.StockChanges)
            {
                await _hubContext.Clients.All.SendAsync("ReceiveStockUpdate", s.ProductId, s.NewStock);
            }

            return Ok(new
            {
                Message = "Sipariş başarıyla oluşturuldu.",
                result.OrderId,
                result.SubTotal,
                result.DiscountAmount,
                result.TotalAmount
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetMyOrders()
        {
            // EF Core ile ilişkili tabloları (Include/ThenInclude) çekiyoruz
            var orders = await _context.Orders
                .Where(o => o.UserId == CurrentUserId)
                .OrderByDescending(o => o.Id)
                .Select(o => new {
                    o.Id,
                    o.OrderDate,
                    o.Status,
                    o.SubTotal,
                    o.DiscountAmount,
                    o.TotalAmount,
                    Items = o.OrderItems.Select(oi => new {
                        oi.Product.Name,
                        oi.Quantity,
                        oi.UnitPrice,
                        SubTotal = oi.Quantity * oi.UnitPrice
                    })
                })
                .ToListAsync();

            return Ok(orders);
        }

        [HttpGet("invoice/{orderId}")]
        public async Task<IActionResult> DownloadInvoice(int orderId)
        {
            // İlgili siparişi ve ürün detaylarını veritabanından çek
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == CurrentUserId);

            if (order == null) return NotFound("Sipariş bulunamadı.");

            // QuestPDF topluluk lisansını (ücretsiz kullanım) onayla
            QuestPDF.Settings.License = LicenseType.Community;

            // UTC olarak saklanan sipariş zamanını Türkiye saatine çevir
            var orderTime = TimeZoneInfo.ConvertTimeFromUtc(order.OrderDate, TurkeyTz);

            // PDF Belgesini Tasarla
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Header().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("KAYSERİ OTO YEDEK PARÇA B2B").SemiBold().FontSize(20).FontColor(Colors.Orange.Darken2);
                            col.Item().Text("Resmi Olmayan Sipariş Özeti").FontSize(14).FontColor(Colors.Grey.Medium);
                        });
                        row.ConstantItem(100).AlignRight().Text($"Sipariş No: #{order.Id}").SemiBold().FontSize(14);
                    });

                    page.Content().PaddingVertical(1, Unit.Centimetre).Column(col =>
                    {
                        col.Item().PaddingBottom(10).Text($"Tarih: {orderTime:dd.MM.yyyy HH:mm}").FontSize(10);

                        col.Item().Table(table =>
                        {
                            // Sütun genişlikleri
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(); // Ürün Adı (Esnek)
                                columns.ConstantColumn(60); // Miktar
                                columns.ConstantColumn(80); // Birim Fiyat
                                columns.ConstantColumn(80); // Toplam
                            });

                            // Tablo Başlıkları
                            table.Header(header =>
                            {
                                header.Cell().BorderBottom(1).Padding(5).Text("Ürün Adı").SemiBold();
                                header.Cell().BorderBottom(1).Padding(5).AlignRight().Text("Miktar").SemiBold();
                                header.Cell().BorderBottom(1).Padding(5).AlignRight().Text("Birim Fiyat").SemiBold();
                                header.Cell().BorderBottom(1).Padding(5).AlignRight().Text("Toplam").SemiBold();
                            });

                            // Sipariş Edilen Ürünleri Tabloya Ekle
                            foreach (var item in order.OrderItems)
                            {
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(item.Product.Name);
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text($"{item.Quantity} Adet");
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text($"{item.UnitPrice:N2} ₺");
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text($"{item.Quantity * item.UnitPrice:N2} ₺");
                            }
                        });

                        // Ara toplam, iskonto ve net tutar
                        col.Item().PaddingTop(15).AlignRight().Column(totals =>
                        {
                            totals.Item().AlignRight().Text($"Ara Toplam: {order.SubTotal:N2} ₺");
                            totals.Item().AlignRight().Text($"Bayi İskontosu (%{order.DiscountRate * 100:N0}): -{order.DiscountAmount:N2} ₺");
                            totals.Item().PaddingTop(4).AlignRight().Text($"NET TOPLAM: {order.TotalAmount:N2} ₺")
                                .SemiBold().FontSize(14).FontColor(Colors.Red.Medium);
                        });
                    });

                    // Footer
                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Sayfa ");
                        x.CurrentPageNumber();
                        x.Span(" / ");
                        x.TotalPages();
                    });
                });
            });

            // PDF'i byte dizisi olarak oluştur ve dosyaya çevir
            var pdfBytes = document.GeneratePdf();
            return File(pdfBytes, "application/pdf", $"Siparis_Faturasi_{order.Id}.pdf");
        }
    }
}