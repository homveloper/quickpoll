using QuickPoll.Core.Interfaces;
using QuickPoll.Infrastructure.Data;
using QuickPoll.Web.Middleware;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddRazorPages();
builder.Services.AddHttpContextAccessor();

// Add Redis connection
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var connectionString = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
    var configuration = ConfigurationOptions.Parse(connectionString);
    return ConnectionMultiplexer.Connect(configuration);
});

// Add application services
builder.Services.AddScoped<IPollRepository, RedisPollRepository>();
builder.Services.AddScoped<IPollService, QuickPoll.Core.Services.PollService>();

// Add logging
builder.Services.AddLogging(logging =>
{
    logging.ClearProviders();
    logging.AddConsole();
    logging.AddDebug();
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // app.UseHsts(); // Disabled for development
}

// Disable HTTPS redirection for development environment
// app.UseHttpsRedirection();
app.UseStaticFiles();

// Add rate limiting middleware
app.UseMiddleware<RateLimitingMiddleware>();

app.UseRouting();

app.MapRazorPages();

// Add endpoint to check voting status with tab ID
app.MapPost("/Poll/{id}/CheckVoteStatus", async (string id, IPollService pollService, HttpContext context, IWebHostEnvironment env) =>
{
    if (!context.Request.HasFormContentType)
    {
        return Results.BadRequest("Invalid form data");
    }

    var form = await context.Request.ReadFormAsync();

    // Generate voter hash based on environment
    string voterHash;
    if (env.IsDevelopment())
    {
        form.TryGetValue("tabId", out var tabId);
        voterHash = QuickPoll.Core.Services.PollService.GenerateVoterHashForDevelopment(tabId.ToString() ?? "");
    }
    else
    {
        var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var userAgent = context.Request.Headers.UserAgent.ToString();
        voterHash = QuickPoll.Core.Services.PollService.GenerateVoterHash(ipAddress, userAgent);
    }

    var hasVoted = await pollService.HasVotedAsync(id, voterHash);

    return Results.Json(new { hasVoted });
});

// Add HTMX voting endpoint
app.MapPost("/Poll/{id}/Vote", async (string id, IPollService pollService, HttpContext context, IWebHostEnvironment env) =>
{
    // Read form data
    if (!context.Request.HasFormContentType)
    {
        return Results.BadRequest("Invalid form data");
    }

    var form = await context.Request.ReadFormAsync();
    if (!form.TryGetValue("optionIndex", out var optionIndexValue) ||
        !int.TryParse(optionIndexValue, out var optionIndex))
    {
        return Results.BadRequest("Missing or invalid optionIndex");
    }

    // Generate voter hash based on environment
    string voterHash;
    if (env.IsDevelopment())
    {
        // Development: Use tab ID for per-tab voting
        form.TryGetValue("tabId", out var tabId);
        voterHash = QuickPoll.Core.Services.PollService.GenerateVoterHashForDevelopment(tabId.ToString() ?? "");
    }
    else
    {
        // Production: Use IP + UserAgent for security
        var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var userAgent = context.Request.Headers.UserAgent.ToString();
        voterHash = QuickPoll.Core.Services.PollService.GenerateVoterHash(ipAddress, userAgent);
    }

    var success = await pollService.SubmitVoteAsync(id, optionIndex, voterHash);

    if (!success)
    {
        context.Response.StatusCode = 400;
        return Results.BadRequest("Unable to submit vote");
    }

    var poll = await pollService.GetPollByIdAsync(id);
    if (poll == null)
        return Results.NotFound();

    return Results.Content(await RenderPartialToString(context, "_PollResults", poll), "text/html");
});

static Task<string> RenderPartialToString(HttpContext context, string viewName, object model)
{
    // For simplicity, we'll return a basic HTML response
    // In a real implementation, you'd use a proper view renderer
    var poll = model as QuickPoll.Core.Entities.Poll;
    if (poll == null) return Task.FromResult("");

    var html = $@"
    <div class=""poll-results"">
        <h5 class=""mb-3"">Results ({poll.TotalVotes} vote{(poll.TotalVotes != 1 ? "s" : "")})</h5>";

    if (poll.TotalVotes == 0)
    {
        html += @"<p class=""text-muted"">No votes yet. Be the first to vote!</p>";
    }
    else
    {
        for (int i = 0; i < poll.Options.Count; i++)
        {
            var option = poll.Options[i];
            var percentage = poll.TotalVotes > 0 ? (option.Votes * 100.0 / poll.TotalVotes) : 0;

            html += $@"
            <div class=""mb-3"">
                <div class=""d-flex justify-content-between mb-1"">
                    <span class=""fw-medium"">{option.Text}</span>
                    <span class=""text-muted"">{option.Votes} vote{(option.Votes != 1 ? "s" : "")} ({percentage:F1}%)</span>
                </div>
                <div class=""progress"" style=""height: 25px;"">
                    <div class=""progress-bar bg-primary"" role=""progressbar""
                         style=""width: {percentage:F1}%""
                         aria-valuenow=""{percentage}"" aria-valuemin=""0"" aria-valuemax=""100"">
                    </div>
                </div>
            </div>";
        }

        html += $@"
        <div class=""mt-3"">
            <small class=""text-muted"">
                Last vote: {poll.LastVoteAt:MMM dd, yyyy 'at' h:mm tt}
            </small>
        </div>";
    }

    html += "</div>";
    return Task.FromResult(html);
}

app.Run();

public partial class Program { }
