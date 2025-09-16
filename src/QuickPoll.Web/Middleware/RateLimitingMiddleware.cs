using StackExchange.Redis;
using System.Text.Json;

namespace QuickPoll.Web.Middleware;

public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IDatabase _database;
    private readonly ILogger<RateLimitingMiddleware> _logger;

    // Token bucket configuration
    private const int MaxTokens = 10; // Maximum tokens in bucket
    private const int RefillRate = 1; // Tokens added per second
    private const int RefillInterval = 1000; // Milliseconds

    public RateLimitingMiddleware(RequestDelegate next, IConnectionMultiplexer connectionMultiplexer, ILogger<RateLimitingMiddleware> logger)
    {
        _next = next;
        _database = connectionMultiplexer.GetDatabase();
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Only apply rate limiting to voting endpoints
        if (context.Request.Path.StartsWithSegments("/Poll") &&
            context.Request.Method == "POST" &&
            context.Request.Path.Value?.Contains("/Vote") == true)
        {
            var clientId = GetClientIdentifier(context);
            var isAllowed = await IsRequestAllowedAsync(clientId);

            if (!isAllowed)
            {
                context.Response.StatusCode = 429; // Too Many Requests
                context.Response.ContentType = "application/json";

                var response = JsonSerializer.Serialize(new
                {
                    error = "Rate limit exceeded",
                    message = "Too many votes. Please wait before voting again.",
                    retryAfter = RefillInterval / 1000
                });

                await context.Response.WriteAsync(response);
                return;
            }
        }

        await _next(context);
    }

    private async Task<bool> IsRequestAllowedAsync(string clientId)
    {
        var bucketKey = $"rate_limit:{clientId}";
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        try
        {
            // Use Lua script for atomic token bucket operations
            var luaScript = @"
                local bucket_key = KEYS[1]
                local now = tonumber(ARGV[1])
                local max_tokens = tonumber(ARGV[2])
                local refill_rate = tonumber(ARGV[3])
                local refill_interval = tonumber(ARGV[4])

                local bucket_data = redis.call('HMGET', bucket_key, 'tokens', 'last_refill')
                local tokens = tonumber(bucket_data[1]) or max_tokens
                local last_refill = tonumber(bucket_data[2]) or now

                -- Calculate tokens to add based on time elapsed
                local time_elapsed = now - last_refill
                local tokens_to_add = math.floor(time_elapsed / refill_interval) * refill_rate
                tokens = math.min(max_tokens, tokens + tokens_to_add)

                -- Check if request can be processed
                if tokens >= 1 then
                    tokens = tokens - 1
                    redis.call('HMSET', bucket_key, 'tokens', tokens, 'last_refill', now)
                    redis.call('EXPIRE', bucket_key, 300) -- 5 minute expiry
                    return 1
                else
                    redis.call('HMSET', bucket_key, 'tokens', tokens, 'last_refill', now)
                    redis.call('EXPIRE', bucket_key, 300)
                    return 0
                end
            ";

            var result = await _database.ScriptEvaluateAsync(
                luaScript,
                new RedisKey[] { bucketKey },
                new RedisValue[] { now, MaxTokens, RefillRate, RefillInterval }
            );

            return result.ToString() == "1";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in rate limiting for client {ClientId}", clientId);
            // On error, allow the request to proceed
            return true;
        }
    }

    private static string GetClientIdentifier(HttpContext context)
    {
        // Create a composite identifier from IP and User Agent
        var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var userAgent = context.Request.Headers.UserAgent.ToString();

        // Simple hash to create a consistent identifier
        var identifier = $"{ipAddress}:{userAgent}";
        return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(identifier));
    }
}