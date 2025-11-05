using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using MessagingService.Models;

namespace MessagingService.Services;

public class MessageBroadcaster
{
    private readonly List<WebSocket> _sockets = new();

    public async Task HandleWebSocketAsync(WebSocket socket)
    {
        lock (_sockets)
            _sockets.Add(socket);

        var buffer = new byte[1024];
        while (socket.State == WebSocketState.Open)
        {
            var result = await socket.ReceiveAsync(buffer, CancellationToken.None);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                lock (_sockets)
                    _sockets.Remove(socket);
                await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed", CancellationToken.None);
            }
        }
    }

    public async Task BroadcastAsync(Message msg)
    {
        var json = JsonSerializer.Serialize(msg);
        var data = Encoding.UTF8.GetBytes(json);
        List<WebSocket> toRemove = new();

        lock (_sockets)
        {
            foreach (var socket in _sockets)
            {
                if (socket.State == WebSocketState.Open)
                    socket.SendAsync(data, WebSocketMessageType.Text, true, CancellationToken.None);
                else
                    toRemove.Add(socket);
            }

            foreach (var s in toRemove)
                _sockets.Remove(s);
        }
    }
}
