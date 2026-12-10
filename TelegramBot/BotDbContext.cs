using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace TelegramBot;

public class BotDbContext : DbContext
{
    public DbSet<TelegramUser> Users => Set<TelegramUser>();
    public DbSet<TelegramMessage> Messages => Set<TelegramMessage>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlite("Data Source=pvtelegrambot.db");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TelegramUser>(entity =>
        {
            entity.HasKey(u => u.Id);

            entity.HasIndex(u => u.TelegramId)
                .IsUnique();

            entity.Property(u => u.Username)
                .HasMaxLength(100);

            entity.Property(u => u.FirstName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(u => u.LastName)
                .HasMaxLength(100);

            entity.Property(u => u.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<TelegramMessage>(entity =>
        {
            entity.HasKey(m => m.Id);

            entity.Property(m => m.Text)
                .HasMaxLength(4096);

            entity.Property(m => m.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(m => m.Sender)
                .WithMany(u => u.Messages)
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(m => m.TelegramId);
        });
    }
}