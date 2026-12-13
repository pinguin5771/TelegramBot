using System;
using System.Collections.Generic;
using System.Text;

namespace TelegramBot;

public class TelegramUser
{
    public int Id { get; set; }
    public long TelegramId { get; set; }
    public string? Username { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<TelegramMessage> Messages { get; set; } = new();
}