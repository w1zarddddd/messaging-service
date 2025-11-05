using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Net.WebSockets;
using MessagingService.DAL;
using MessagingService.Services;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ---------- ЛОГИРОВАНИЕ ----------
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.SetMinimumLevel(LogLevel.Information);

// ---------- DEPENDENCY INJECTION ----------
builder.Services.AddScoped<IMessageRepository, MessageRepository>();
builder.Services.AddSingleton<WebSocketBroadcaster>();
builder.Services.AddSingleton<MessageBroadcaster>();

// ---------- CONTROLLERS + SWAGGER ----------
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
//builder.Services.AddSwaggerGen();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Version = "v1",
        Title = "Messaging Service API",
        Description = "REST API для обмена сообщениями: отправка и получение истории сообщений.",
        Contact = new OpenApiContact
        {
            Name = "MessagingService Dev Team",
            Email = "https://github.com/w1zarddddd"
        },
        License = new OpenApiLicense
        {
            Name = "MIT License",
            Url = new Uri("https://opensource.org/licenses/MIT")
        }
    });
});

// ---------- SIGNALR ----------
builder.Services.AddSignalR();

var app = builder.Build();

var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
logger.LogInformation("Приложение запускается в окружении: {Environment}", app.Environment.EnvironmentName);

// ---------- SWAGGER ----------
if (app.Environment.IsDevelopment() || app.Environment.IsProduction())
{
    app.UseSwagger();
    //app.UseSwaggerUI();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Messaging Service API v1");
        c.RoutePrefix = string.Empty; // чтобы Swagger открывался по http://localhost:8080/
    });
    logger.LogInformation("Swagger UI активирован");
}

// ---------- STATIC FILES ----------
app.UseDefaultFiles(); // index.html, send.html и т.п.
app.UseStaticFiles();
logger.LogInformation("Раздача статических файлов включена");

// ---------- ROUTING ----------
app.UseRouting();
app.UseWebSockets();

// Получаем экземпляр WS-броадкастера из DI
var wsBroadcaster = app.Services.GetRequiredService<WebSocketBroadcaster>();
logger.LogInformation("🔌 WebSocketBroadcaster инициализирован");

// ---------- WEBSOCKET ENDPOINT ----------
app.Map("/ws", async context =>
{
    var log = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("WebSocket");

    if (context.WebSockets.IsWebSocketRequest)
    {
        using var ws = await context.WebSockets.AcceptWebSocketAsync();
        var id = wsBroadcaster.Add(ws);
        log.LogInformation(" WebSocket клиент подключён: ID={Id}, IP={IP}",
            id, context.Connection.RemoteIpAddress);

        try
        {
            var buffer = new byte[1024 * 4];
            while (ws.State == WebSocketState.Open)
            {
                var result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    log.LogInformation("WebSocket клиент запрашивает закрытие: ID={Id}", id);
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Ошибка при работе WebSocket клиента ID={Id}", id);
        }
        finally
        {
            await wsBroadcaster.RemoveAsync(id);
            log.LogInformation("WebSocket клиент отключён: ID={Id}", id);
        }
    }
    else
    {
        logger.LogWarning("Получен не WebSocket-запрос на /ws от {IP}", context.Connection.RemoteIpAddress);
        context.Response.StatusCode = 400;
    }
});

// ---------- CONTROLLERS ----------
app.MapControllers();

// ---------- RUN ----------
logger.LogInformation("Приложение запущено и ожидает подключения...");
app.Run();
