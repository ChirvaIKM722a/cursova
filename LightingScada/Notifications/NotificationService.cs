namespace LightingScada.Notifications;

/// <summary>Розсилає повідомлення в усі налаштовані канали.</summary>
public class NotificationService
{
    private readonly List<INotificationChannel> _channels;

    public NotificationService(IEnumerable<INotificationChannel> channels)
    {
        _channels = new List<INotificationChannel>(channels);
    }

    public IReadOnlyList<INotificationChannel> Channels
    {
        get { return _channels; }
    }

    // Повертає кількість каналів, які доставили повідомлення
    public async Task<int> SendAsync(string message)
    {
        int delivered = 0;

        foreach (INotificationChannel channel in _channels)
        {
            if (!channel.IsConfigured)
            {
                continue;
            }

            bool ok = await channel.SendAsync(message);
            if (ok)
            {
                delivered++;
            }
        }

        return delivered;
    }
}
