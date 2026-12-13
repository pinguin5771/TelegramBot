
using Microsoft.EntityFrameworkCore;

namespace TelegramBot;

public class BotDbContext : DbContext
{
    public DbSet<TelegramUser> Users => Set<TelegramUser>();
    public DbSet<TelegramMessage> Messages => Set<TelegramMessage>();
    public DbSet<Reminder> Reminders => Set<Reminder>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        string connectionString =
            Environment.GetEnvironmentVariable("DB_CONNECTION")!;

        optionsBuilder.UseNpgsql(connectionString);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TelegramUser>()
            .HasIndex(u => u.TelegramId)
            .IsUnique();

        modelBuilder.Entity<TelegramMessage>()
            .HasOne(m => m.Sender)
            .WithMany(u => u.Messages)
            .HasForeignKey(m => m.SenderId);

        modelBuilder.Entity<Reminder>()
            .HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId);
    }
}
