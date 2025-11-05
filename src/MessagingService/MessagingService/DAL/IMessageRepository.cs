using MessagingService.Models;

public interface IMessageRepository
{
    Task<Message> AddMessageAsync(long clientSeq, string text);
    Task<IList<Message>> GetMessagesAsync(DateTimeOffset from, DateTimeOffset to);
}
