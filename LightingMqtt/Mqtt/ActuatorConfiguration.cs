using BuildingLightingSystem.Actuators;
using BuildingLightingSystem.Sensors;

namespace LightingMqtt.Mqtt;

/// <summary>Правило спрацювання: зв'язує датчик, виконавчий механізм і MQTT-топік стану.</summary>
public class ActuatorConfiguration
{
    public string Name { get; }
    public IActuator Actuator { get; }
    public Sensor ControlSensor { get; }
    public string Topic { get; }

    // Рівень, при якому механізм вмикається, і рівень, при якому вимикається.
    // Різниця між ними (гістерезис) не дає механізму перемикатися на межі.
    public double OnLevel { get; }
    public double OffLevel { get; }

    // true  - вмикати, коли значення ВИЩЕ за OnLevel
    // false - вмикати, коли значення НИЖЧЕ за OnLevel (освітлення при темряві)
    public bool OnWhenAbove { get; }

    // Останній стан, який було опубліковано в MQTT
    public bool? PublishedState { get; set; }

    public ActuatorConfiguration(
        string name,
        IActuator actuator,
        Sensor controlSensor,
        string topic,
        double onLevel,
        double offLevel,
        bool onWhenAbove)
    {
        Name = name;
        Actuator = actuator;
        ControlSensor = controlSensor;
        Topic = topic;
        OnLevel = onLevel;
        OffLevel = offLevel;
        OnWhenAbove = onWhenAbove;
    }

    // Повертає причину, якщо стан механізму змінився, інакше null
    public string? Evaluate()
    {
        double value = ControlSensor.Value;

        if (!Actuator.IsOn && ShouldTurnOn(value))
        {
            Actuator.TurnOn();
            return $"{ControlSensor.Name} = {Math.Round(value, 1)} {ControlSensor.Unit}, " +
                   $"{(OnWhenAbove ? "above" : "below")} {OnLevel}";
        }

        if (Actuator.IsOn && ShouldTurnOff(value))
        {
            Actuator.TurnOff();
            return $"{ControlSensor.Name} = {Math.Round(value, 1)} {ControlSensor.Unit}, " +
                   $"back to normal ({OffLevel})";
        }

        return null;
    }

    private bool ShouldTurnOn(double value) =>
        OnWhenAbove ? value >= OnLevel : value <= OnLevel;

    private bool ShouldTurnOff(double value) =>
        OnWhenAbove ? value <= OffLevel : value >= OffLevel;
}
