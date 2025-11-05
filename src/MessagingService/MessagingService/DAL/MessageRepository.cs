using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Npgsql;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MessagingService.Models;

namespace MessagingService.DAL
{
    public class MessageRepository : IMessageRepository
    {
        private readonly string _conn;
        private readonly ILogger<MessageRepository> _logger;

        public MessageRepository(IConfiguration config, ILogger<MessageRepository> logger)
        {
            _conn = config.GetConnectionString("Postgres") ??
                    config["ConnectionStrings:DefaultConnection"];
            _logger = logger;
        }

        public async Task<Message> AddMessageAsync(long clientSeq, string text)
        {
            const string sql = @"
INSERT INTO messages (client_seq, text, created_at)
VALUES (@seq, @text, CURRENT_TIMESTAMP AT TIME ZONE 'UTC')
RETURNING id, client_seq, text, created_at;";

            try
            {
                _logger.LogInformation("Добавление сообщения: ClientSeq={ClientSeq}, Text={Text}", clientSeq, text);

                await using var c = new NpgsqlConnection(_conn);
                await c.OpenAsync();
                _logger.LogDebug("Подключение к базе данных успешно установлено.");

                await using var cmd = new NpgsqlCommand(sql, c);
                cmd.Parameters.AddWithValue("seq", clientSeq);
                cmd.Parameters.AddWithValue("text", text ?? "");

                await using var rdr = await cmd.ExecuteReaderAsync();
                if (await rdr.ReadAsync())
                {
                    var message = new Message
                    {
                        Id = rdr.GetInt64(rdr.GetOrdinal("id")),
                        ClientSeq = rdr.GetInt64(rdr.GetOrdinal("client_seq")),
                        Text = rdr.GetString(rdr.GetOrdinal("text")),
                        CreatedAt = rdr.GetFieldValue<DateTime>(rdr.GetOrdinal("created_at"))
                    };

                    _logger.LogInformation("Сообщение добавлено в базу: {@Message}", message);
                    return message;
                }

                _logger.LogWarning("Не удалось вставить сообщение — возвращён пустой результат.");
                throw new Exception("Insert failed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при добавлении сообщения (ClientSeq={ClientSeq})", clientSeq);
                throw;
            }
        }

        public async Task<IList<Message>> GetMessagesAsync(DateTimeOffset from, DateTimeOffset to)
        {
            const string sql = @"
SELECT id, client_seq, text, created_at
FROM messages
WHERE created_at >= @from AND created_at <= @to
ORDER BY created_at ASC;";

            var list = new List<Message>();
            try
            {
                _logger.LogInformation("Получение сообщений за период: From={From}, To={To}", from, to);

                await using var c = new NpgsqlConnection(_conn);
                await c.OpenAsync();
                _logger.LogDebug("Подключение к базе данных успешно установлено.");

                await using var cmd = new NpgsqlCommand(sql, c);
                cmd.Parameters.AddWithValue("from", NpgsqlTypes.NpgsqlDbType.TimestampTz, from);
                cmd.Parameters.AddWithValue("to", NpgsqlTypes.NpgsqlDbType.TimestampTz, to);

                await using var rdr = await cmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync())
                {
                    var message = new Message
                    {
                        Id = rdr.GetInt64(rdr.GetOrdinal("id")),
                        ClientSeq = rdr.GetInt64(rdr.GetOrdinal("client_seq")),
                        Text = rdr.GetString(rdr.GetOrdinal("text")),
                        CreatedAt = rdr.GetFieldValue<DateTime>(rdr.GetOrdinal("created_at"))
                    };
                    list.Add(message);
                }

                _logger.LogInformation("Получено сообщений: {Count}", list.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении сообщений за период: From={From}, To={To}", from, to);
                throw;
            }

            return list;
        }
    }
}
