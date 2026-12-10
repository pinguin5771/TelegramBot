using System;
using System.Collections.Generic;
using System.Text;

namespace TelegramBot;

public class TelegramUser
{
    public int Id { get; set; }
    public long TelegramId { get; set; }
    public string? Username { get; set; }
    public string FirstName { get; set; }
    public string? LastName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public List<TelegramMessage> Messages { get; set; } = [];
}