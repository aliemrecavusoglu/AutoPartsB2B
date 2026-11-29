using AutoPartsB2B.Core.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace AutoPartsB2B.WebAPI
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
        {
            if (exception is BusinessException be)
            {
                context.Response.StatusCode = be.StatusCode;
                await context.Response.WriteAsJsonAsync(new { message = be.Message }, ct);
                return true;
            }

            // Beklenmeyen hata: detay sadece log'a, kullanıcıya genel mesaj
            _logger.LogError(exception, "Beklenmeyen hata: {Path}", context.Request.Path);
            context.Response.StatusCode = 500;
            await context.Response.WriteAsJsonAsync(new { message = "Beklenmeyen bir hata oluştu." }, ct);
            return true;
        }
    }
}
