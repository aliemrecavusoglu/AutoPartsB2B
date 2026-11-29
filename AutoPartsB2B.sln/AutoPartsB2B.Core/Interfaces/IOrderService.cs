using AutoPartsB2B.Core.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AutoPartsB2B.Core.Interfaces
{
    public record StockChange(int ProductId, int NewStock);

    public record PlaceOrderResult(
        int OrderId,
        decimal SubTotal,
        decimal DiscountAmount,
        decimal TotalAmount,
        List<StockChange> StockChanges);

    public interface IOrderService
    {
        Task<PlaceOrderResult> PlaceOrderAsync(int userId, IEnumerable<CartItemDto> items);
    }
}
