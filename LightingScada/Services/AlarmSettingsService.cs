using System.Text.Json;
using BuildingLightingSystem.Entities;

namespace LightingScada.Services;


public class AlarmLimit
{
    public string Topic { get; set; } = "";
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Min { get; set; }
    public int Max { get; set; }
    public int RangeMin { get; set; }
    public int RangeMax { get; set; }
}


public class AlarmSettingsService
{
    private readonly object _lock = new();
    private readonly string _filePath;
    private readonly ILogger<AlarmSettingsService> _logger;

    private readonly List<AlarmLimit> _limits = new()
    {
        new AlarmLimit
        {
            Topic = Topics.SensorLight,
            Name = "Освітленість (room1)",
            Unit = "лк",
            Min = 0,      // 0 — нижню межу вимкнено (значення не може бути меншим за 0)
            Max = 350,
            RangeMin = 0,
            RangeMax = 1000
        }
    };

    private record SavedLimit(string Topic, int Min, int Max);

    public AlarmSettingsService(IHostEnvironment environment, ILogger<AlarmSettingsService> logger)
    {
        _logger = logger;
        _filePath = Path.Combine(environment.ContentRootPath, "App_Data", "alarm-limits.json");
        Load();
    }

    public IReadOnlyList<AlarmLimit> GetAll()
    {
        lock (_lock)
        {
            return _limits.Select(Copy).ToList();
        }
    }

    public int GetMax(string topic)
    {
        lock (_lock)
        {
            return _limits.FirstOrDefault(l => l.Topic == topic)?.Max ?? int.MaxValue;
        }
    }

   
    public bool UpdateLimits(string topic, int min, int max)
    {
        lock (_lock)
        {
            AlarmLimit? limit = _limits.FirstOrDefault(l => l.Topic == topic);
            if (limit == null ||
                min < limit.RangeMin || max > limit.RangeMax ||
                min > max)
            {
                return false;
            }

            limit.Min = min;
            limit.Max = max;
            Save();
            return true;
        }
    }

    private static AlarmLimit Copy(AlarmLimit l) => new()
    {
        Topic = l.Topic, Name = l.Name, Unit = l.Unit,
        Min = l.Min, Max = l.Max, RangeMin = l.RangeMin, RangeMax = l.RangeMax
    };

    private void Load()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return;
            }

            var saved = JsonSerializer.Deserialize<List<SavedLimit>>(File.ReadAllText(_filePath));
            foreach (SavedLimit s in saved ?? new())
            {
                AlarmLimit? limit = _limits.FirstOrDefault(l => l.Topic == s.Topic);
                if (limit != null && s.Min >= limit.RangeMin && s.Max <= limit.RangeMax && s.Min <= s.Max)
                {
                    limit.Min = s.Min;
                    limit.Max = s.Max;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Не вдалося прочитати межі тривоги: {Message}", ex.Message);
        }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            var data = _limits.Select(l => new SavedLimit(l.Topic, l.Min, l.Max)).ToList();
            File.WriteAllText(_filePath, JsonSerializer.Serialize(data));
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Не вдалося зберегти межі тривоги: {Message}", ex.Message);
        }
    }
}
