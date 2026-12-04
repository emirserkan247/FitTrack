using FitTrack.Application.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace FitTrack.API.Middleware;

public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await next(ctx);
        }
        catch (AppException ex)
        {
            await Write(ctx, ex.StatusCode, ex.Message);
        }
        catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            await Write(ctx, StatusCodes.Status413PayloadTooLarge, "Yüklenen dosya çok büyük (en fazla 5 MB olabilir).");
        }
        catch (BadHttpRequestException ex)
        {
            await Write(ctx, StatusCodes.Status400BadRequest, string.IsNullOrWhiteSpace(ex.Message) ? "Geçersiz istek." : "Geçersiz istek biçimi.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Beklenmeyen hata");
            // Dışarıya stack trace veya iç istisna detayı asla sızdırılmaz
            await Write(ctx, 500, "Beklenmeyen bir hata oluştu.");
        }
    }

    private static Task Write(HttpContext ctx, int status, string detail)
    {
        if (ctx.Response.HasStarted) return Task.CompletedTask;
        ctx.Response.StatusCode = status;
        return ctx.Response.WriteAsJsonAsync(new ProblemDetails { Status = status, Title = detail });
    }
}
