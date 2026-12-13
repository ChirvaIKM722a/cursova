using LightingScada.Data;
using LightingScada.Models;

namespace LightingScada.Services;


public class HistoryRecorderService : BackgroundService
{
    private readonly SensorDataStore _store;
    private readonly IServiceScopeFactory _scopes;
    private readonly IConfiguration _config;
    private readonly ILogger<HistoryRecorderService> _logger;


    private readonly Dictionary<string, DateTimeOffset> _lastSaved = new();

    public HistoryRecorderService(
        SensorDataStore store,
        IServiceScopeFactory scopes,
        IConfiguration config,
        ILogger<HistoryRecorderService> logger)
    {
        _store = store;
        _scopes = scopes;
        _config = config;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int seconds = Math.Max(1, _config.GetValue("History:IntervalSeconds", 10));
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(seconds));

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await SaveNewReadingsAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // зупинка застосунку
        }
    }

    private async Task SaveNewReadingsAsync(CancellationToken cancellationToken)
    {
        List<SensorReading> fresh = new();
        foreach (SensorReading reading in _store.GetAll())
        {
            if (!_lastSaved.TryGetValue(reading.Topic, out DateTimeOffset last) ||
                reading.MeasuredAtUtc > last)
            {
                fresh.Add(reading);
            }
        }

        if (fresh.Count == 0)
        {
            return;
        }

        try
        {
            using IServiceScope scope = _scopes.CreateScope();
            ApplicationDbContext db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            foreach (SensorReading reading in fresh)
            {
                db.SensorSamples.Add(new SensorSample
                {
                    Topic = reading.Topic,
                    Value = reading.Value,
                    Unit = reading.Unit,
                    MeasuredAtUtc = reading.MeasuredAtUtc,
                    SavedBy = "auto"
                });
            }

            await db.SaveChangesAsync(cancellationToken);

            foreach (SensorReading reading in fresh)
            {
                _lastSaved[reading.Topic] = reading.MeasuredAtUtc;
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Не вдалося зберегти історію: {Message}", ex.Message);
        }
    }
}
