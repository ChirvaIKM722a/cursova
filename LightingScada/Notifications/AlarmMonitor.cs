using LightingScada.Models;
using LightingScada.Services;

namespace LightingScada.Notifications;

/// <summary>
/// Серверна перевірка порогів. Для кожного датчика пам'ятає стан і пише лише при зміні:
/// норма -> аварія або аварія -> норма. Повторна аварія раніше ніж через Cooldown не надсилається.
/// </summary>
public class AlarmMonitor
{
    private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(1);

    private readonly AlarmSettingsService _settings;
    private readonly NotificationService _notifications;
    private readonly Dictionary<string, AlarmState> _states =
        new Dictionary<string, AlarmState>();
    private readonly object _lock = new object();

    public AlarmMonitor(AlarmSettingsService settings,
        NotificationService notifications)
    {
        _settings = settings;
        _notifications = notifications;
    }

    public async Task CheckAsync(SensorReading reading)
    {
        // Поріг береться з налаштувань при кожній перевірці, тому зміна на сторінці Settings діє одразу
        AlarmLimit? limit = FindLimit(reading.Topic);
        if (limit == null)
        {
            return;
        }

        string? message = null;

        // Всередині lock не можна await, тому відправка нижче, після нього
        lock (_lock)
        {
            AlarmState state = GetState(reading.Topic);
            bool exceeded = reading.Value > limit.Max;
            string time = DateTime.Now.ToString("HH:mm:ss");

            if (exceeded)
            {
                state.Active = true;
                DateTime now = DateTime.UtcNow;

                if (!state.AlarmSent && now - state.LastAlarmSentUtc >= Cooldown)
                {
                    state.AlarmSent = true;
                    state.LastAlarmSentUtc = now;
                    message = "АВАРІЯ " + time + "\n"
                        + limit.Name + ": " + reading.Value.ToString("F1")
                        + " " + limit.Unit + " (поріг " + limit.Max + ")";
                }
            }
            else if (state.Active)
            {
                state.Active = false;

                if (state.AlarmSent)
                {
                    state.AlarmSent = false;
                    message = "НОРМА " + time + "\n"
                        + limit.Name + ": " + reading.Value.ToString("F1")
                        + " " + limit.Unit + " (поріг " + limit.Max + ")";
                }
            }
        }

        if (message != null)
        {
            await _notifications.SendAsync(message);
        }
    }

    private AlarmLimit? FindLimit(string topic)
    {
        foreach (AlarmLimit limit in _settings.GetAll())
        {
            if (limit.Topic == topic)
            {
                return limit;
            }
        }

        return null;
    }

    private AlarmState GetState(string topic)
    {
        if (!_states.ContainsKey(topic))
        {
            _states[topic] = new AlarmState();
        }

        return _states[topic];
    }

    private class AlarmState
    {
        public bool Active { get; set; }

        public bool AlarmSent { get; set; }

        public DateTime LastAlarmSentUtc { get; set; } = DateTime.MinValue;
    }
}
