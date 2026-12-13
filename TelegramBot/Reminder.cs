using System;
using System.Collections.Generic;
using System.Text;

namespace TelegramBot;

public class Reminder
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public TelegramUser? User { get; set; }

    public string Text { get; set; } = string.Empty;

    public DateTime RemindAt { get; set; }

    public bool IsSent { get; set; } = false;
}
