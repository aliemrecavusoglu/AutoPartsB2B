using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AutoPartsB2B.WebAPI.Hubs
{
    [Authorize]
    public class StockHub : Hub
    {
        // Bayiler sadece dinleyici olacağı için bu merkeze şimdilik metod yazmıyoruz
        // Sadece bağlantı noktası (Hub) olarak görev yapacak
    }
}