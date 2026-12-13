using System.Text.Json;
using LightingScada.Models;
using Microsoft.Extensions.Options;
using MQTTnet;

namespace LightingScada.Services;

/// <summary>Публікує команди керування в MQTT. Підключається до брокера за потреби.</summary>
public class MqttCommandPublisher
{
    private readonly MqttSettings _settings;
    private readonly ILogger<MqttCommandPublisher> _logger;
    private readonly IMqttClient _client;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public MqttCommandPublisher(
        IOptions<MqttSettings> settings,
        ILogger<MqttCommandPublisher> logger)
    {
        _settings = settings.Value;
        _logger = logger;
        _client = new MqttClientFactory().CreateMqttClient();
    }

    // true — команду прийняв брокер; false — помилка обміну (повідомлення в лог)
    public async Task<bool> PublishAsync(string topic, object payload)
    {
        await _lock.WaitAsync();
        try
        {
            if (!_client.IsConnected)
            {
                var options = new MqttClientOptionsBuilder()
                    .WithTcpServer(_settings.Host, _settings.Port)
                    .WithClientId(_settings.ClientId + "-commands")
                    .Build();

                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await _client.ConnectAsync(options, timeout.Token);
            }

            string json = JsonSerializer.Serialize(payload);
            var message = new MqttApplicationMessageBuilder()
                .WithTopic(topic)
                .WithPayload(json)
                .Build();

            await _client.PublishAsync(message);
            _logger.LogInformation("MQTT-команда {Topic}: {Payload}", topic, json);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Не вдалося надіслати команду {Topic}: {Message}", topic, ex.Message);
            return false;
        }
        finally
        {
            _lock.Release();
        }
    }
}
