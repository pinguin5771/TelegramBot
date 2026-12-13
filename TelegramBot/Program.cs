
using Microsoft.EntityFrameworkCore;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

using TelegramBot;

string botToken = Environment.GetEnvironmentVariable("BOT_TOKEN")!;

var bot = new TelegramBotClient(botToken);

using (var db = new BotDbContext())
{
    await db.Database.EnsureCreatedAsync();
}

var keyboard = new ReplyKeyboardMarkup(new[]
{
    new KeyboardButton("➕ Створити нагадування"),
    new KeyboardButton("📋 Мої нагадування")
})
{
    ResizeKeyboard = true
};

var timeKeyboard = new ReplyKeyboardMarkup(new[]
{
    new KeyboardButton("Через 5 хвилин"),
    new KeyboardButton("Через 10 хвилин"),
    new KeyboardButton("Через 30 хвилин"),
    new KeyboardButton("Через 1 годину"),
    new KeyboardButton("Скасувати")
})
{
    ResizeKeyboard = true
};

var pendingReminders = new Dictionary<long, string>();
var waitingForText = new HashSet<long>();

var me = await bot.GetMe();
Console.WriteLine($"Бот @{me.Username} запущений!");

async Task HandleUpdate(
    ITelegramBotClient botClient,
    Update update,
    CancellationToken cancellationToken)
{
    if (update.Message is { } message && message.Text is { } text)
    {
        long chatId = message.Chat.Id;

        using var db = new BotDbContext();

        var user = await db.Users.FirstOrDefaultAsync(
            u => u.TelegramId == chatId,
            cancellationToken);

        if (user == null)
        {
            user = new TelegramUser
            {
                TelegramId = chatId,
                FirstName = message.Chat.FirstName,
                LastName = message.Chat.LastName,
                Username = message.Chat.Username
            };

            db.Users.Add(user);
            await db.SaveChangesAsync(cancellationToken);
        }

        db.Messages.Add(new TelegramMessage
        {
            TelegramId = message.MessageId,
            SenderId = user.Id,
            Text = text,
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);

        if (text == "/start")
        {
            await botClient.SendMessage(
                chatId,
                "Привіт! Обери дію:",
                replyMarkup: keyboard,
                cancellationToken: cancellationToken);
        }
        else if (text == "➕ Створити нагадування")
        {
            waitingForText.Add(chatId);
            pendingReminders.Remove(chatId);

            await botClient.SendMessage(
                chatId,
                "Напиши текст нагадування:",
                cancellationToken: cancellationToken);
        }
        else if (text == "Скасувати")
        {
            waitingForText.Remove(chatId);
            pendingReminders.Remove(chatId);

            await botClient.SendMessage(
                chatId,
                "Створення скасовано.",
                replyMarkup: keyboard,
                cancellationToken: cancellationToken);
        }
        else if (waitingForText.Contains(chatId))
        {
            pendingReminders[chatId] = text;
            waitingForText.Remove(chatId);

            await botClient.SendMessage(
                chatId,
                "Коли нагадати?",
                replyMarkup: timeKeyboard,
                cancellationToken: cancellationToken);
        }
        else if (pendingReminders.ContainsKey(chatId))
        {
            int minutes = text switch
            {
                "Через 5 хвилин" => 5,
                "Через 10 хвилин" => 10,
                "Через 30 хвилин" => 30,
                "Через 1 годину" => 60,
                _ => 0
            };

            if (minutes == 0)
            {
                await botClient.SendMessage(
                    chatId,
                    "Обери час кнопкою:",
                    replyMarkup: timeKeyboard,
                    cancellationToken: cancellationToken);

                return;
            }

            db.Reminders.Add(new Reminder
            {
                UserId = user.Id,
                Text = pendingReminders[chatId],
                RemindAt = DateTime.UtcNow.AddMinutes(minutes)
            });

            await db.SaveChangesAsync(cancellationToken);
            pendingReminders.Remove(chatId);

            await botClient.SendMessage(
                chatId,
                "✅ Нагадування створено!",
                replyMarkup: keyboard,
                cancellationToken: cancellationToken);
        }
        else if (text == "📋 Мої нагадування")
        {
            var reminders = await db.Reminders
                .Where(r => r.UserId == user.Id)
                .OrderBy(r => r.RemindAt)
                .ToListAsync(cancellationToken);

            if (reminders.Count == 0)
            {
                await botClient.SendMessage(
                    chatId,
                    "У тебе поки немає нагадувань.",
                    replyMarkup: keyboard,
                    cancellationToken: cancellationToken);
            }

            foreach (var reminder in reminders)
            {
                string status = reminder.IsSent ? "✅ Надіслано" : "⏳ Очікує";

                var inlineKeyboard = new InlineKeyboardMarkup(
                    InlineKeyboardButton.WithCallbackData(
                        "🗑️ Видалити",
                        $"delete_{reminder.Id}"));

                await botClient.SendMessage(
                    chatId,
                    $"🔔 {reminder.Text}\n" +
                    $"🕒 {reminder.RemindAt.ToLocalTime():dd.MM.yyyy HH:mm}\n" +
                    status,
                    replyMarkup: inlineKeyboard,
                    cancellationToken: cancellationToken);
            }
        }
        else
        {
            await botClient.SendMessage(
                chatId,
                "Скористайся кнопками меню.",
                replyMarkup: keyboard,
                cancellationToken: cancellationToken);
        }
    }
    else if (update.CallbackQuery is { } query)
    {
        if (query.Data != null && query.Message != null &&
            query.Data.StartsWith("delete_"))
        {
            int id = int.Parse(query.Data.Replace("delete_", ""));

            using var db = new BotDbContext();

            var user = await db.Users.FirstOrDefaultAsync(
                u => u.TelegramId == query.From.Id,
                cancellationToken);

            if (user != null)
            {
                var reminder = await db.Reminders.FirstOrDefaultAsync(
                    r => r.Id == id && r.UserId == user.Id,
                    cancellationToken);

                if (reminder != null)
                {
                    db.Reminders.Remove(reminder);
                    await db.SaveChangesAsync(cancellationToken);

                    await botClient.EditMessageText(
                        query.Message.Chat.Id,
                        query.Message.MessageId,
                        "🗑️ Нагадування видалено.",
                        cancellationToken: cancellationToken);
                }
            }

            await botClient.AnswerCallbackQuery(
                query.Id,
                cancellationToken: cancellationToken);
        }
    }
}

async Task CheckReminders()
{
    while (true)
    {
        using var db = new BotDbContext();

        var reminders = await db.Reminders
            .Include(r => r.User)
            .Where(r => !r.IsSent && r.RemindAt <= DateTime.UtcNow)
            .ToListAsync();

        foreach (var reminder in reminders)
        {
            await bot.SendMessage(
                reminder.User!.TelegramId,
                $"🔔 Нагадування!\n\n{reminder.Text}");

            reminder.IsSent = true;
        }

        await db.SaveChangesAsync();
        await Task.Delay(5000);
    }
}

bot.StartReceiving(
    HandleUpdate,
    (botClient, exception, cancellationToken) =>
    {
        Console.WriteLine(exception.Message);
        return Task.CompletedTask;
    });

_ = CheckReminders();

await Task.Delay(Timeout.Infinite);
