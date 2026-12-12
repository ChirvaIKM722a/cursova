using System.Text.Json;
using BuildingLightingSystem.Actuators;
using BuildingLightingSystem.Sensors;
using LightingMqtt.Mqtt;
using MQTTnet;

Console.OutputEncoding = System.Text.Encoding.UTF8;

const string BrokerHost = "127.0.0.1";
const int BrokerPort = 1883;
const string BaseTopic = "lighting/1/sensors/room1";
const string LightingStateTopic = "lighting/1/actuators/lighting/state";
const string DimmerStateTopic = "lighting/1/actuators/dimmer/state";


var lightSensor = new LightSensor(250);
var motionSensor = new MotionSensor(true);


var sensors = new List<SensorConfiguration>
{
    new(lightSensor,  $"{BaseTopic}/light",  "lx"),
    new(motionSensor, $"{BaseTopic}/motion", "bool")
};


ActuatorConfiguration[] actuators =
[
    new("Lighting", new Relay(), lightSensor, LightingStateTopic,
        onLevel: 250, offLevel: 350, onWhenAbove: false),
    new("Dimmer", new Dimmer(), lightSensor, DimmerStateTopic,
        onLevel: 150, offLevel: 250, onWhenAbove: false),
];


var factory = new MqttClientFactory();
using var mqttClient = factory.CreateMqttClient();

var options = new MqttClientOptionsBuilder()
    .WithTcpServer(BrokerHost, BrokerPort)
    .WithClientId("lighting-simulator-1")
    .Build();

await mqttClient.ConnectAsync(options);
Console.WriteLine($"Підключено до MQTT-брокера {BrokerHost}:{BrokerPort}");

// Симуляція працює безперервно, поки її не зупинять (Ctrl+C)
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

        await Task.Delay(TimeSpan.FromSeconds(2), cts.Token);
    }
}
catch (OperationCanceledException)
{
    // зупинка користувачем
}

await mqttClient.DisconnectAsync();
Console.WriteLine("Симуляцію завершено.");


static async Task UpdateActuatorAsync(IMqttClient mqttClient, ActuatorConfiguration configuration)
{
    string? reason = configuration.Evaluate();
    bool isOn = configuration.Actuator.IsOn;

    if (reason is null && configuration.PublishedState == isOn)
    {
        return;
    }

    string payload = JsonSerializer.Serialize(new
    {
        isOn = isOn,
        reason = reason ?? "initial state",
        changedAtUtc = DateTimeOffset.UtcNow
    });


    var message = new MqttApplicationMessageBuilder()
        .WithTopic(configuration.Topic)
        .WithPayload(payload)
        .WithRetainFlag()
        .Build();

    await mqttClient.PublishAsync(message);
    configuration.PublishedState = isOn;

    Console.WriteLine($"[PUB] {configuration.Topic} -> {payload}");
}

record SensorConfiguration(Sensor Sensor, string Topic, string Unit);
