namespace MessagingService.Models;

public class Message
{
    public long Id { get; set; }
    public long ClientSeq { get; set; }
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
