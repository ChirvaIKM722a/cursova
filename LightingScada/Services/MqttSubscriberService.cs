using System.Text;
using System.Text.Json;
using BuildingLightingSystem.Entities;
using LightingScada.Models;
using LightingScada.Notifications;
using Microsoft.Extensions.Options;
using MQTTnet;

namespace LightingScada.Services;

public class MqttSubscriberService : BackgroundService
{
    private readonly MqttSettings _settings;
    private readonly SensorDataStore _store;
    private readonly ActuatorStateCache _actuatorCache;
    private readonly AlarmMonitor _alarms;
    private readonly ILogger<MqttSubscriberService> _logger;

    public MqttSubscriberService(
        IOptions<MqttSettings> settings,
        SensorDataStore store,
        ActuatorStateCache actuatorCache,
        AlarmMonitor alarms,
        ILogger<MqttSubscriberService> logger)
    {
        _settings = settings.Value;
        _store = store;
        _actuatorCache = actuatorCache;
        _alarms = alarms;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new MqttClientFactory();
        using var client = factory.CreateMqttClient();

        client.ApplicationMessageReceivedAsync += async e =>
        {
            try
            {
                string topic = e.ApplicationMessage.Topic;
                string payload = Encoding.UTF8.GetString(e.ApplicationMessage.Payload);

                using var doc = JsonDocument.Parse(payload);
                var root = doc.RootElement;


                if (topic.Contains("/actuators/"))
                {
                    _actuatorCache.Update(new ActuatorState
                    {
                        Topic = topic,
                        IsOn = root.GetProperty("isOn").GetBoolean(),
                        Mode = root.TryGetProperty("mode", out var modeEl)
                            ? modeEl.GetString() ?? "auto"
                            : "auto",
                        OnLevel = root.TryGetProperty("onLevel", out var onEl) ? onEl.GetDouble() : 0,
                        OffLevel = root.TryGetProperty("offLevel", out var offEl) ? offEl.GetDouble() : 0,
                        Reason = root.TryGetProperty("reason", out var reason)
                            ? reason.GetString() ?? ""
                            : "",
                        ChangedAtUtc = root.GetProperty("changedAtUtc").GetDateTimeOffset()
                    });
                    return;
                }


                var reading = new SensorReading(
                    topic,
                    root.GetProperty("value").GetDouble(),
                    root.GetProperty("unit").GetString() ?? "",
                    root.GetProperty("measuredAtUtc").GetDateTimeOffset(),
                    DateTimeOffset.UtcNow);

                _store.Update(reading);


                await _alarms.CheckAsync(reading);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не вдалося обробити MQTT-повідомлення");
            }
        };

        var options = new MqttClientOptionsBuilder()
            .WithTcpServer(_settings.Host, _settings.Port)
            .WithClientId(_settings.ClientId)
            .Build();

        var subscribeOptions = new MqttClientSubscribeOptionsBuilder()
            .WithTopicFilter(f => f.WithTopic(_settings.TopicFilter))
            .WithTopicFilter(f => f.WithTopic(_settings.ActuatorTopicFilter))
            .Build();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!client.IsConnected)
                {
                    await client.ConnectAsync(options, stoppingToken);
                    await client.SubscribeAsync(subscribeOptions, stoppingToken);
                    _logger.LogInformation("MQTT: підключено, підписка на {Sensors} і {Actuators}",
                        _settings.TopicFilter, _settings.ActuatorTopicFilter);
                }
                _store.IsConnected = client.IsConnected;
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _store.IsConnected = false;
                _logger.LogWarning("MQTT: помилка підключення: {Message}", ex.Message);
            }

            try { await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken); }
            catch (OperationCanceledException) { break; }
        }

        _store.IsConnected = false;
    }
}
