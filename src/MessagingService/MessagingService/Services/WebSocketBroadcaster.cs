using MessagingService.Models;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace MessagingService.Services
{
    public class WebSocketBroadcaster
    {
        private readonly ConcurrentDictionary<string, WebSocket> _sockets = new();
        private readonly ILogger<WebSocketBroadcaster> _log;

        public WebSocketBroadcaster(ILogger<WebSocketBroadcaster> logger) => _log = logger;

        public string Add(WebSocket ws)
        {
            var id = Guid.NewGuid().ToString("N");
            _sockets[id] = ws;
            _log.LogInformation("WS connected {Id}, total {Count}", id, _sockets.Count);
            return id;
        }

        public async Task RemoveAsync(string id)
        {
            if (_sockets.TryRemove(id, out var ws))
            {
                try { await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None); } catch { }
                _log.LogInformation("WS removed {Id}", id);
            }
        }

        public async Task BroadcastAsync(Message msg)
        {
            var payload = JsonSerializer.Serialize(msg);
            var bytes = Encoding.UTF8.GetBytes(payload);
            var arr = new ArraySegment<byte>(bytes);

            var tasks = new List<Task>();
            foreach (var kv in _sockets)
            {
                var ws = kv.Value;
                if (ws.State == WebSocketState.Open)
                    tasks.Add(ws.SendAsync(arr, WebSocketMessageType.Text, true, CancellationToken.None));
                else
                    _ = RemoveAsync(kv.Key);
            }
            await Task.WhenAll(tasks);
        }
    }
}
