using Microsoft.EntityFrameworkCore;
using Telegram.Bot;
using Telegram.Bot.Types.ReplyMarkups;
using TelegramBot;

// Environment Variables

//const string botToken = "9185092702:AAHV-wYWY12ugpM35En7PvD7fpGGUm3zdN0";
string? botToken = Environment.GetEnvironmentVariable("BOT_TOKEN");

// Якщо програма не знайшла токена від тг боота в змінних оточення
if (string.IsNullOrWhiteSpace(botToken))
    throw new ApplicationException("Telegram bot token is not set");

// Об'єкт для доступу в БД та ініціалізуємо БД
var dbContext = new BotDbContext();
await dbContext.Database.EnsureCreatedAsync();

//ENV BOT_TOKEN
// Environment.GetEnvironmentVariable("BOT_TOKEN");
// docker run -e BOT_TOKEN=............. mytgbot

var bot = new TelegramBotClient(botToken);

var me = await bot.GetMe();

Console.WriteLine($"Bot @{me.Username} started!");

//Код всередині виконується кожен раз коли вашому боту щось написали
// msg - дані про прилетівше повідомлення 
bot.OnMessage += async (msg, type) =>
{
    //if (msg.Text != null)
    //    await bot.SendMessage(msg.Chat.Id, msg.Text);
    Console.WriteLine($"User {msg.Chat.Username} (id: {msg.Chat.Id}) >> {msg.Text}");

    // Шукаємо відправника в нашій БД по TelegramId
    var tgUser = await dbContext.Users.FirstOrDefaultAsync(u => u.TelegramId == msg.Chat.Id);

    // Якщо не знайшли
    if(tgUser == null)
    {
        tgUser = new TelegramUser
        {
            TelegramId = msg.Chat.Id,
            FirstName = msg.Chat.FirstName,
            LastName = msg.Chat.LastName,
            Username = msg.Chat.Username
        };

        dbContext.Users.Add(tgUser);
        await dbContext.SaveChangesAsync();
    }

    // Зберігаємо повідомлення
    dbContext.Messages.Add(new TelegramMessage
    {
        CreatedAt = DateTime.Now,
        SenderId = tgUser.Id,
        TelegramId = msg.Id,
        Text = msg.Text
    });
    await dbContext.SaveChangesAsync();

    //if(msg.Text != null)
    //{

    //}
    //else if(msg.Sticker != null) 
    //{
    
    //}

    await bot.SendMessage(
        chatId: msg.Chat.Id,
        text: $"You wrote: {msg.Text}",
        replyMarkup: 
        new ReplyKeyboardMarkup (
            new List<KeyboardButton>() { 
                new KeyboardButton("Hello"),
                new KeyboardButton("Banana")
            })
        );
};

//await Task.Delay(-1);
if(Console.ReadLine() == "/exit")
{
    dbContext.Dispose();
    Environment.Exit(0);
}