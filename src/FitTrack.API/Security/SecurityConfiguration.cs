using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Threading.RateLimiting;
using FitTrack.Application.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FitTrack.API.Security;

public class RateLimitSettings
{
    public const string SectionName = "RateLimiting";
    public int AiPhotoDailyLimit { get; set; } = 10;
    public int AiWorkoutDailyLimit { get; set; } = 5;
    public int AuthPerMinuteLimit { get; set; } = 15;
    public int GlobalPerMinuteLimit { get; set; } = 120;
}

public static class RateLimitPolicies
{
    public const string AiPhotoDaily = "AiPhotoDaily";
    public const string AiWorkoutDaily = "AiWorkoutDaily";
    public const string AuthBurst = "AuthBurst";
}

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Kullanıcı kimliğini yalnızca doğrulanmış JWT claim'lerinden okur (route/query/body asla kullanılmaz — IDOR koruması).
    /// </summary>
    public static Guid GetRequiredUserId(this ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (Guid.TryParse(raw, out var userId) && userId != Guid.Empty)
            return userId;

        throw new UnauthorizedAppException("Geçersiz oturum bilgisi. Lütfen tekrar giriş yapın.");
    }
}

public static class SecurityConfiguration
{
    public static IServiceCollection AddAppRateLimiting(this IServiceCollection services, IConfiguration config)
    {
        var s = config.GetSection(RateLimitSettings.SectionName).Get<RateLimitSettings>() ?? new RateLimitSettings();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Genel flood koruması (kullanıcı veya IP başına dakikada 120 istek)
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
            {
                var key = GetUserOrIpKey(ctx);
                return RateLimitPartition.GetFixedWindowLimiter($"global:{key}", _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = Math.Max(30, s.GlobalPerMinuteLimit),
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
            });

            // Giriş / kayıt brute-force koruması (IP başına dakikada 15 istek)
            options.AddPolicy(RateLimitPolicies.AuthBurst, ctx =>
            {
                var ip = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter($"auth:{ip}", _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = Math.Max(5, s.AuthPerMinuteLimit),
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
            });

            // Günlük AI Fotoğraf Analizi kotası (kullanıcı başına 24 saatte maks. 10 istek)
            options.AddPolicy(RateLimitPolicies.AiPhotoDaily, ctx =>
            {
                var userKey = GetUserOrIpKey(ctx);
                return RateLimitPartition.GetFixedWindowLimiter($"ai-photo:{userKey}", _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = Math.Max(1, s.AiPhotoDailyLimit),
                    Window = TimeSpan.FromHours(24),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
            });

            // Günlük AI Antrenman Üretimi kotası (kullanıcı başına 24 saatte maks. 5 istek; useAi=false ise sınırsız)
            options.AddPolicy(RateLimitPolicies.AiWorkoutDaily, ctx =>
            {
                if (ctx.Request.Query.TryGetValue("useAi", out var raw)
                    && bool.TryParse(raw.ToString(), out var useAi)
                    && !useAi)
                {
                    return RateLimitPartition.GetNoLimiter("workout-rules-only");
                }

                var userKey = GetUserOrIpKey(ctx);
                return RateLimitPartition.GetFixedWindowLimiter($"ai-workout:{userKey}", _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = Math.Max(1, s.AiWorkoutDailyLimit),
                    Window = TimeSpan.FromHours(24),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
            });

            options.OnRejected = async (context, token) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }

                var policyName = context.HttpContext.GetEndpoint()
                    ?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;

                var message = policyName switch
                {
                    RateLimitPolicies.AiPhotoDaily =>
                        $"Günlük yapay zeka fotoğraf analizi kotanız doldu (günde en fazla {s.AiPhotoDailyLimit} analiz). Yarın tekrar deneyebilir veya akıllı arama / manuel ekleme yapabilirsiniz.",
                    RateLimitPolicies.AiWorkoutDaily =>
                        $"Günlük yapay zeka antrenman üretimi kotanız doldu (günde en fazla {s.AiWorkoutDailyLimit} üretim). 'Hızlı Üret (Kural + wger)' seçeneğini kota sınırı olmadan kullanabilirsiniz.",
                    RateLimitPolicies.AuthBurst =>
                        "Çok fazla giriş/kayıt denemesi yapıldı. Güvenliğiniz için lütfen 1 dakika bekleyip tekrar deneyin.",
                    _ =>
                        "Çok fazla istek gönderdiniz. Lütfen kısa bir süre bekleyip tekrar deneyin."
                };

                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = message
                }, cancellationToken: token);
            };
        });

        return services;
    }

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
    {
        return app.Use(async (ctx, next) =>
        {
            var h = ctx.Response.Headers;
            h["X-Content-Type-Options"] = "nosniff";
            h["X-Frame-Options"] = "DENY";
            h["Referrer-Policy"] = "strict-origin-when-cross-origin";
            h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

            // Swagger kendi inline script'lerini kullandığı için sıkı CSP'yi uygulama ve API yollarına uygula
            if (!ctx.Request.Path.StartsWithSegments("/swagger"))
            {
                h["Content-Security-Policy"] =
                    "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; font-src 'self' https://fonts.gstatic.com; img-src 'self' data: blob: https:; connect-src 'self'; frame-ancestors 'none'; base-uri 'self'";
            }

            await next();
        });
    }

    private static string GetUserOrIpKey(HttpContext ctx)
    {
        var uid = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? ctx.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!string.IsNullOrWhiteSpace(uid)) return $"u:{uid}";
        return $"ip:{ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";
    }
}
