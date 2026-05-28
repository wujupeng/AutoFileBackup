using AutoFileSystem.Server.Hubs;
using AutoFileSystem.Server.Services;
using AutoFileSystem.Server.Components;
using AutoFileSystem.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

var versionFile = Path.Combine(AppContext.BaseDirectory, "version.txt");
var appVersion = "";
if (File.Exists(versionFile))
{
    appVersion = File.ReadAllText(versionFile).Trim();
}
if (string.IsNullOrWhiteSpace(appVersion))
{
    appVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown";
}
builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
{
    ["AppVersion"] = appVersion
});

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSignalR(options =>
{
    options.KeepAliveInterval = TimeSpan.FromSeconds(10);
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(120);
});

// Add DbContext
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "BKSystemAuth_V2"; // Force new cookie to reset sessions
        options.LoginPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    });

// Force Authentication by Default - REMOVED to fix static asset loading
// builder.Services.AddAuthorizationBuilder()
//    .AddFallbackPolicy("FallbackPolicy", policy => policy.RequireAuthenticatedUser());


// Add Blazor services
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Register Custom Auth State Provider
builder.Services.AddCascadingAuthenticationState();


// Register AgentStateService as Singleton
builder.Services.AddSingleton<AgentStateService>();
// Register UserService as Singleton
builder.Services.AddSingleton<UserService>();
builder.Services.AddSingleton<UiActionStore>();

// Register Server TUI
builder.Services.AddHostedService<ServerTUI>();

// Configure Logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.SetMinimumLevel(LogLevel.Trace);
builder.Logging.AddFilter("Microsoft.AspNetCore.SignalR", LogLevel.Trace);
builder.Logging.AddFilter("Microsoft.AspNetCore.Http.Connections", LogLevel.Trace);

if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    builder.WebHost.UseUrls("http://0.0.0.0:35001");
}

var app = builder.Build();

Console.WriteLine("=================================================");
Console.WriteLine($"   AutoFileSystem Server - Version {appVersion}");
Console.WriteLine("=================================================");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseStaticFiles();
app.UseAntiforgery();

app.UseAuthentication();
app.UseAuthorization();
app.UseWebSockets();

var remoteStreamRegistry = new RemoteStreamRegistry();

app.MapControllers();
app.MapHub<BackupHub>("/backuphub");
app.Map("/remotestream", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    var role = context.Request.Query["role"].ToString();
    var agentId = context.Request.Query["agentId"].ToString();
    if (string.IsNullOrWhiteSpace(agentId))
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    if (string.Equals(role, "agent", StringComparison.OrdinalIgnoreCase))
    {
        await remoteStreamRegistry.HandleAgentAsync(agentId, socket, context.RequestAborted);
    }
    else
    {
        await remoteStreamRegistry.HandleViewerAsync(agentId, socket, context.RequestAborted);
    }
});
app.MapGet("/health", () => Results.Ok(new { status = "ok", version = appVersion }));
app.MapGet("/download/client.zip", () =>
{
    var filePath = Path.Combine(AppContext.BaseDirectory, "wwwroot", "download", "client.zip");
    return File.Exists(filePath)
        ? Results.File(filePath, "application/zip", "client.zip")
        : Results.NotFound();
});

// Map Blazor Components
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program { }

internal sealed class RemoteStreamRegistry
{
    private readonly ConcurrentDictionary<string, RemoteStreamSession> _sessions = new();

    public async Task HandleAgentAsync(string agentId, WebSocket socket, CancellationToken cancellationToken)
    {
        var session = _sessions.GetOrAdd(agentId, _ => new RemoteStreamSession());
        await session.SetAgentAsync(socket, cancellationToken);
    }

    public async Task HandleViewerAsync(string agentId, WebSocket socket, CancellationToken cancellationToken)
    {
        var session = _sessions.GetOrAdd(agentId, _ => new RemoteStreamSession());
        await session.AddViewerAsync(socket, cancellationToken);
    }
}

internal sealed class RemoteStreamSession
{
    private readonly ConcurrentDictionary<string, WebSocket> _viewers = new();
    private WebSocket? _agent;

    public async Task SetAgentAsync(WebSocket socket, CancellationToken cancellationToken)
    {
        _agent = socket;
        await ReceiveAgentLoopAsync(socket, cancellationToken);
    }

    public async Task AddViewerAsync(WebSocket socket, CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid().ToString("N");
        _viewers[id] = socket;
        await ReceiveViewerLoopAsync(id, socket, cancellationToken);
    }

    private async Task ReceiveAgentLoopAsync(WebSocket socket, CancellationToken cancellationToken)
    {
        var buffer = new byte[64 * 1024];
        while (socket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
        {
            using var ms = new MemoryStream();
            WebSocketReceiveResult? result;
            do
            {
                result = await socket.ReceiveAsync(buffer, cancellationToken);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "closed", cancellationToken);
                    return;
                }
                ms.Write(buffer, 0, result.Count);
            } while (!result.EndOfMessage);

            var payload = ms.ToArray();
            foreach (var kvp in _viewers)
            {
                var viewer = kvp.Value;
                if (viewer.State != WebSocketState.Open) continue;
                await viewer.SendAsync(payload, WebSocketMessageType.Binary, true, cancellationToken);
            }
        }
    }

    private async Task ReceiveViewerLoopAsync(string id, WebSocket socket, CancellationToken cancellationToken)
    {
        var buffer = new byte[8 * 1024];
        try
        {
            while (socket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
            {
                var result = await socket.ReceiveAsync(buffer, cancellationToken);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "closed", cancellationToken);
                    break;
                }
            }
        }
        finally
        {
            _viewers.TryRemove(id, out _);
        }
    }
}
