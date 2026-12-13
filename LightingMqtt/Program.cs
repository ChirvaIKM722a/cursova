using System.Text;
using System.Text.Json;
using BuildingLightingSystem.Actuators;
using BuildingLightingSystem.Entities;
using BuildingLightingSystem.Sensors;
using LightingMqtt.Mqtt;
using MQTTnet;

Console.OutputEncoding = Encoding.UTF8;

const string BrokerHost = "127.0.0.1";
const int BrokerPort = 1883;

var lightSensor = new LightSensor(250);
var motionSensor = new MotionSensor(true);

var sensors = new List<SensorConfiguration>
{
    new(lightSensor, Topics.SensorLight, "lx"),
    new(motionSensor, Topics.SensorMotion, "bool")
};


ActuatorConfiguration[] actuators =
[
    new("Освітлення", new Relay(), lightSensor, Topics.LightingState, Topics.LightingCommand,
        onLevel: 250, offLevel: 350, onWhenAbove: false),
    new("Димер", new Dimmer(), lightSensor, Topics.DimmerState, Topics.DimmerCommand,
        onLevel: 150, offLevel: 250, onWhenAbove: false),
];


var gate = new SemaphoreSlim(1, 1);

var factory = new MqttClientFactory();
using var mqttClient = factory.CreateMqttClient();

var options = new MqttClientOptionsBuilder()
    .WithTcpServer(BrokerHost, BrokerPort)
    .WithClientId("lighting-simulator-1")
    .Build();


mqttClient.ApplicationMessageReceivedAsync += async e =>
{
    string topic = e.ApplicationMessage.Topic;
    string payload = Encoding.UTF8.GetString(e.ApplicationMessage.Payload);

    await gate.WaitAsync();
    try
    {
        await HandleCommandAsync(topic, payload);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[CMD] Помилка обробки команди {topic}: {ex.Message}");
    }
    finally
    {
        gate.Release();
    }
};

await mqttClient.ConnectAsync(options);
await mqttClient.SubscribeAsync(new MqttClientSubscribeOptionsBuilder()
    .WithTopicFilter(f => f.WithTopic(Topics.CommandFilter))
    .Build());
Console.WriteLine($"Підключено до MQTT-брокера {BrokerHost}:{BrokerPort}, команди: {Topics.CommandFilter}");


using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

try
{
    for (int iteration = 1; ; iteration++)
    {
        await gate.WaitAsync(cts.Token);
        try
        {
            Console.WriteLine($"--- Цикл {iteration} ---");

            foreach (var (sensor, topic, unit) in sensors)
            {
                sensor.ReadValue();

                string payload = JsonSerializer.Serialize(new
                {
                    value = Math.Round(sensor.Value, 2),
                    unit = unit,
                    measuredAtUtc = DateTimeOffset.UtcNow
                });

                var message = new MqttApplicationMessageBuilder()
                    .WithTopic(topic)
                    .WithPayload(payload)
                    .Build();

                await mqttClient.PublishAsync(message);
                Console.WriteLine($"[PUB] {topic} {payload}");
            }

            foreach (var actuator in actuators)
            {
                await UpdateActuatorAsync(mqttClient, actuator);
            }
        }
        finally
        {
            gate.Release();
        }

        await Task.Delay(TimeSpan.FromSeconds(2), cts.Token);
    }
}
catch (OperationCanceledException)
{
    // зупинка користувачем
}

await mqttClient.DisconnectAsync();
Console.WriteLine("Симуляцію завершено.");



async Task HandleCommandAsync(string topic, string payload)
{
    using var doc = JsonDocument.Parse(payload);
    var root = doc.RootElement;

    string user = root.TryGetProperty("user", out var userEl)
        ? userEl.GetString() ?? "web"
        : "web";

    
    if (topic == Topics.ScenarioCommand)
    {
        if (root.TryGetProperty("light", out var lightEl) &&
            Enum.TryParse<LightScenario>(lightEl.GetString(), true, out var lightScenario))
        {
            lightSensor.Scenario = lightScenario;
        }

        if (root.TryGetProperty("motion", out var motionEl) &&
            Enum.TryParse<MotionScenario>(motionEl.GetString(), true, out var motionScenario))
        {
            motionSensor.Scenario = motionScenario;
        }

        Console.WriteLine($"[CMD] Сценарій ({user}): світло = {lightSensor.Scenario}, рух = {motionSensor.Scenario}");
        return;
    }

    ActuatorConfiguration? configuration = actuators.FirstOrDefault(a => a.CommandTopic == topic);
    if (configuration is null)
    {
        Console.WriteLine($"[CMD] Невідома тема команди: {topic}");
        return;
    }

    
    if (root.TryGetProperty("onLevel", out var onEl) && root.TryGetProperty("offLevel", out var offEl))
    {
        if (!configuration.TrySetLevels(onEl.GetDouble(), offEl.GetDouble(), user, out string error))
        {
            Console.WriteLine($"[CMD] Відхилено уставки {configuration.Name}: {error}");
            return;
        }
        Console.WriteLine($"[CMD] Уставки {configuration.Name} ({user}): {configuration.OnLevel} / {configuration.OffLevel}");
    }

    
    string? mode = root.TryGetProperty("mode", out var modeEl) ? modeEl.GetString() : null;

    if (mode == "manual")
    {
        bool turnOn = root.TryGetProperty("isOn", out var isOnEl)
            ? isOnEl.GetBoolean()
            : configuration.Actuator.IsOn;
        configuration.SetManual(turnOn, user);
        Console.WriteLine($"[CMD] {configuration.Name}: ручний режим ({user}), {(turnOn ? "УВІМК" : "ВИМК")}");
    }
    else if (mode == "auto")
    {
        configuration.SetAuto(user);
        Console.WriteLine($"[CMD] {configuration.Name}: автоматичний режим ({user})");
    }
    else if (mode is not null)
    {
        Console.WriteLine($"[CMD] Невідомий режим: {mode}");
        return;
    }

    await UpdateActuatorAsync(mqttClient, configuration);
}

static async Task UpdateActuatorAsync(IMqttClient mqttClient, ActuatorConfiguration configuration)
{
    string? evaluated = configuration.Evaluate();
    string? pending = configuration.TakePendingReason();
    string? reason = evaluated ?? pending;
    bool isOn = configuration.Actuator.IsOn;

    // Публікуємо лише зміну стану, режиму чи уставок (і перший стан після запуску)
    if (reason is null && !configuration.NeedsPublish && configuration.PublishedState == isOn)
    {
        return;
    }

    string payload = JsonSerializer.Serialize(new
    {
        isOn = isOn,
        mode = configuration.Mode == ControlMode.Manual ? "manual" : "auto",
        onLevel = configuration.OnLevel,
        offLevel = configuration.OffLevel,
        reason = reason ?? "початковий стан",
        changedAtUtc = DateTimeOffset.UtcNow
    });

    // Retain: брокер зберігає останній стан, і веб бачить його одразу після підключення
    var message = new MqttApplicationMessageBuilder()
        .WithTopic(configuration.Topic)
        .WithPayload(payload)
        .WithRetainFlag()
        .Build();

    await mqttClient.PublishAsync(message);
    configuration.MarkPublished(isOn);

    Console.WriteLine($"[PUB] {configuration.Topic} -> {payload}");
}

record SensorConfiguration(Sensor Sensor, string Topic, string Unit);
