using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Threading.RateLimiting;

namespace Adoroid.CarService.API.Extensions;

public static class RateLimitPolicies
{
    public const string Login = "login";
    public const string TokenRefresh = "token-refresh";
    public const string OtpVerification = "otp-verification";
    public const string EmailSending = "email-sending";
    public const string Registration = "registration";
}

public sealed class RateLimitRule
{
    public RateLimitRule() { }

    public RateLimitRule(int permitLimit, int windowSeconds)
    {
        PermitLimit = permitLimit;
        WindowSeconds = windowSeconds;
    }

    public int PermitLimit { get; set; }
    public int WindowSeconds { get; set; }
}

/// <summary>
/// Limits per client. Override any value under the "RateLimiting" configuration section.
/// </summary>
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public bool Enabled { get; set; } = true;

    /// <summary>Applied to every request, per signed-in user or, for anonymous requests, per IP address.</summary>
    public RateLimitRule Global { get; set; } = new(300, 60);

    public RateLimitRule Login { get; set; } = new(10, 60);
    public RateLimitRule TokenRefresh { get; set; } = new(30, 60);
    public RateLimitRule OtpVerification { get; set; } = new(10, 600);
    public RateLimitRule EmailSending { get; set; } = new(5, 900);
    public RateLimitRule Registration { get; set; } = new(5, 3600);
}

public static class RateLimitingExtensions
{
    public static IServiceCollection AddCarServiceRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(RateLimitingOptions.SectionName).Get<RateLimitingOptions>() ?? new RateLimitingOptions();

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = OnRejectedAsync;

            limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            {
                if (!options.Enabled)
                    return RateLimitPartition.GetNoLimiter(string.Empty);

                var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
                var key = userId is not null ? $"user:{userId}" : $"ip:{ClientIp(httpContext)}";

                return RateLimitPartition.GetFixedWindowLimiter(key, _ => FixedWindow(options.Global));
            });

            AddPerIpPolicy(limiter, RateLimitPolicies.Login, options.Login, options.Enabled);
            AddPerIpPolicy(limiter, RateLimitPolicies.TokenRefresh, options.TokenRefresh, options.Enabled);
            AddPerIpPolicy(limiter, RateLimitPolicies.OtpVerification, options.OtpVerification, options.Enabled);
            AddPerIpPolicy(limiter, RateLimitPolicies.EmailSending, options.EmailSending, options.Enabled);
            AddPerIpPolicy(limiter, RateLimitPolicies.Registration, options.Registration, options.Enabled);
        });

        return services;
    }

    /// <summary>
    /// Reads the client IP from X-Forwarded-For only when the request comes from a trusted proxy
    /// (loopback, or an address listed under "ForwardedHeaders:KnownProxies"). Without this, every request
    /// behind a reverse proxy would share the proxy's IP and one client could exhaust everyone's limit.
    /// </summary>
    public static IServiceCollection AddCarServiceForwardedHeaders(this IServiceCollection services, IConfiguration configuration)
    {
        var knownProxies = configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [];

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

            foreach (var proxy in knownProxies)
                options.KnownProxies.Add(IPAddress.Parse(proxy));
        });

        return services;
    }

    private static void AddPerIpPolicy(RateLimiterOptions limiter, string policyName, RateLimitRule rule, bool enabled)
    {
        limiter.AddPolicy(policyName, httpContext => enabled
            ? RateLimitPartition.GetFixedWindowLimiter($"{policyName}:{ClientIp(httpContext)}", _ => FixedWindow(rule))
            : RateLimitPartition.GetNoLimiter(string.Empty));
    }

    private static FixedWindowRateLimiterOptions FixedWindow(RateLimitRule rule) => new()
    {
        PermitLimit = rule.PermitLimit,
        Window = TimeSpan.FromSeconds(rule.WindowSeconds),
        QueueLimit = 0,
        AutoReplenishment = true
    };

    private static string ClientIp(HttpContext httpContext)
        => httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static async ValueTask OnRejectedAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;
        int? retryAfterSeconds = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
            ? (int)Math.Ceiling(retryAfter.TotalSeconds)
            : null;

        if (retryAfterSeconds is not null)
            httpContext.Response.Headers.RetryAfter = retryAfterSeconds.Value.ToString(CultureInfo.InvariantCulture);

        httpContext.RequestServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger("RateLimiting")
            .LogWarning("Rate limit aşıldı. {Method} {Path} IP: {Ip}", httpContext.Request.Method, httpContext.Request.Path, ClientIp(httpContext));

        var detail = retryAfterSeconds is null
            ? "Çok fazla istek gönderildi. Lütfen daha sonra tekrar deneyin."
            : $"Çok fazla istek gönderildi. Lütfen {retryAfterSeconds} saniye sonra tekrar deneyin.";

        await Results.Problem(detail, statusCode: StatusCodes.Status429TooManyRequests, title: "Too Many Requests")
            .ExecuteAsync(httpContext);
    }
}
