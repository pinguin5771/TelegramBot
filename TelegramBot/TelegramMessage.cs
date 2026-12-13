using System;
using System.Collections.Generic;
using System.Text;

namespace TelegramBot;

public class TelegramMessage
{
    public int Id { get; set; }
    public long TelegramId { get; set; }
    public int SenderId { get; set; }
    public TelegramUser? Sender { get; set; }
    public string? Text { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}