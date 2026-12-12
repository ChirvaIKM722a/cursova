namespace LightingScada.Notifications;

/// <summary>Налаштування Telegram-бота (розділ "Telegram" у конфігурації).</summary>
public class TelegramOptions
{
    public bool Enabled { get; set; }

    public string BotToken { get; set; } = "";

    public string ChatId { get; set; } = "";
}
