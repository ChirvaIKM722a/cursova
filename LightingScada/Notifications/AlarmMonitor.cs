using LightingScada.Models;
using LightingScada.Services;

namespace LightingScada.Notifications;

/// <summary>
/// Серверна перевірка допустимих меж. Для кожного датчика пам'ятає стан і пише лише при зміні:
/// норма -> аварія або аварія -> норма. Повторна аварія раніше ніж через Cooldown не надсилається.
/// Поточний стан тривоги віддається мнемосхемі для візуальної індикації.
/// </summary>
public class AlarmMonitor
{
    private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(1);

    private readonly AlarmSettingsService _settings;
    private readonly NotificationService _notifications;
    private readonly Dictionary<string, AlarmState> _states = new();
    private readonly object _lock = new();

    public AlarmMonitor(AlarmSettingsService settings, NotificationService notifications)
    {
        _settings = settings;
        _notifications = notifications;
    }

    public async Task CheckAsync(SensorReading reading)
    {
        // Межі беруться з налаштувань при кожній перевірці, тому зміна на сторінці Settings діє одразу
        AlarmLimit? limit = _settings.GetAll().FirstOrDefault(l => l.Topic == reading.Topic);
        if (limit == null)
        {
            return;
        }

        string? message = null;

        // Всередині lock не можна await, тому відправка нижче, після нього
        lock (_lock)
        {
            AlarmState state = GetState(reading.Topic);
            bool aboveMax = reading.Value > limit.Max;
            bool belowMin = reading.Value < limit.Min;
            bool exceeded = aboveMax || belowMin;
            string time = DateTime.Now.ToString("HH:mm:ss");
            string value = reading.Value.ToString("F1") + " " + limit.Unit;

            if (exceeded)
            {
                state.Active = true;
                DateTime now = DateTime.UtcNow;

                if (!state.AlarmSent && now - state.LastAlarmSentUtc >= Cooldown)
                {
                    state.AlarmSent = true;
                    state.LastAlarmSentUtc = now;
                    message = "АВАРІЯ " + time + "\n" + limit.Name + ": " + value
                        + (aboveMax
                            ? " (вище допустимого максимуму " + limit.Max + ")"
                            : " (нижче допустимого мінімуму " + limit.Min + ")");
                }
            }
            else if (state.Active)
            {
                state.Active = false;

                if (state.AlarmSent)
                {
                    state.AlarmSent = false;
                    message = "НОРМА " + time + "\n" + limit.Name + ": " + value
                        + " (повернулося в межі " + limit.Min + "…" + limit.Max + ")";
                }
            }
        }

        if (message != null)
        {
            await _notifications.SendAsync(message);
        }
    }

    /// <summary>Теми датчиків, які зараз у аварійному стані.</summary>
    public List<string> GetActiveTopics()
    {
        lock (_lock)
        {
            return _states.Where(s => s.Value.Active).Select(s => s.Key).ToList();
        }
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
