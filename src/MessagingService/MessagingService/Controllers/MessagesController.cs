using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using MessagingService.DAL;
using MessagingService.Services;
using System;
using System.Threading.Tasks;

namespace MessagingService.Controllers
{
    public class MessageDto
    {
        public long ClientSeq { get; set; }
        public string Text { get; set; } = "";
    }

    [ApiController]
    [Route("api/[controller]")]
    public class MessagesController : ControllerBase
    {
        private readonly IMessageRepository _repo;
        private readonly WebSocketBroadcaster _broadcaster;
        private readonly ILogger<MessagesController> _logger;

        public MessagesController(
            IMessageRepository repo,
            WebSocketBroadcaster broadcaster,
            ILogger<MessagesController> logger)
        {
            _repo = repo;
            _broadcaster = broadcaster;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> Post([FromBody] MessageDto dto)
        {
            try
            {
                if (dto == null)
                {
                    _logger.LogWarning("POST /api/messages — получен пустой запрос.");
                    return BadRequest("Request body is null");
                }

                if (dto.Text?.Length > 128)
                {
                    _logger.LogWarning("POST /api/messages — слишком длинный текст (ClientSeq={ClientSeq}, Length={Length})", dto.ClientSeq, dto.Text.Length);
                    return BadRequest("Text too long (max 128 chars)");
                }

                _logger.LogInformation("POST /api/messages — добавление нового сообщения: ClientSeq={ClientSeq}, Text={Text}", dto.ClientSeq, dto.Text);

                var rec = await _repo.AddMessageAsync(dto.ClientSeq, dto.Text ?? "");

                _logger.LogDebug("Сообщение сохранено в БД: {@Record}", rec);

                await _broadcaster.BroadcastAsync(rec);
                _logger.LogInformation("Сообщение отправлено через WebSocket: Id={Id}", rec.Id);

                return CreatedAtAction(nameof(GetRange),
                    new { from = rec.CreatedAt.AddMinutes(-1), to = rec.CreatedAt },
                    rec);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при обработке POST /api/messages");
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetRange([FromQuery] DateTimeOffset from, [FromQuery] DateTimeOffset to)
        {
            try
            {
                _logger.LogInformation("GET /api/messages — диапазон From={From}, To={To}", from, to);

                if (from > to)
                {
                    _logger.LogWarning("GET /api/messages — неверный диапазон (from > to). From={From}, To={To}", from, to);
                    return BadRequest("from > to");
                }

                var list = await _repo.GetMessagesAsync(from, to);
                _logger.LogInformation("GET /api/messages — найдено {Count} сообщений.", list.Count);

                return Ok(list);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при обработке GET /api/messages");
                return StatusCode(500, "Internal server error");
            }
        }
    }
}
