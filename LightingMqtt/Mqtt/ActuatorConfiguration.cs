using BuildingLightingSystem.Actuators;
using BuildingLightingSystem.Sensors;

namespace LightingMqtt.Mqtt;

public enum ControlMode
{
    Auto,
    Manual
}

/// <summary>
/// Правило керування механізмом: зв'язує датчик, механізм і MQTT-теми стану та команд.
/// В автоматичному режимі працює гістерезис, у ручному — виконується команда оператора.
/// </summary>
public class ActuatorConfiguration
{
    public string Name { get; }
    public IActuator Actuator { get; }
    public Sensor ControlSensor { get; }
    public string Topic { get; }
    public string CommandTopic { get; }

    // Рівні вмикання та вимикання; різниця між ними (гістерезис) не дає механізму «дребезжати»
    public double OnLevel { get; private set; }
    public double OffLevel { get; private set; }

    // true — вмикати, коли значення ВИЩЕ за OnLevel; false — коли НИЖЧЕ (освітлення при темряві)
    public bool OnWhenAbove { get; }

    // Допустимі межі для уставок
    public double RangeMin { get; }
    public double RangeMax { get; }

    public ControlMode Mode { get; private set; } = ControlMode.Auto;

    // Додаткова умова дозволу вмикання (наприклад, у приміщенні є люди); null — умови немає
    public Func<bool>? Allowed { get; }

    // Останній стан, опублікований у MQTT, і ознака того, що треба опублікувати ще раз
    public bool? PublishedState { get; set; }
    public bool NeedsPublish { get; private set; } = true;

    private string? _pendingReason;

    public ActuatorConfiguration(
        string name,
        IActuator actuator,
        Sensor controlSensor,
        string topic,
        string commandTopic,
        double onLevel,
        double offLevel,
        bool onWhenAbove,
        double rangeMin = 0,
        double rangeMax = 1000,
        Func<bool>? allowed = null)
    {
        Name = name;
        Actuator = actuator;
        ControlSensor = controlSensor;
        Topic = topic;
        CommandTopic = commandTopic;
        OnLevel = onLevel;
        OffLevel = offLevel;
        OnWhenAbove = onWhenAbove;
        RangeMin = rangeMin;
        RangeMax = rangeMax;
        Allowed = allowed;
    }

    // Автоматичний режим: повертає причину, якщо стан змінився, інакше null
    public string? Evaluate()
    {
        if (Mode == ControlMode.Manual)
        {
            return null;
        }

        double value = ControlSensor.Value;
        bool allowed = Allowed?.Invoke() ?? true;

        if (!Actuator.IsOn && allowed && ShouldTurnOn(value))
        {
            Actuator.TurnOn();
            return $"{ControlSensor.Name} = {Math.Round(value, 1)} {ControlSensor.Unit}, " +
                   $"{(OnWhenAbove ? "вище" : "нижче")} {OnLevel}";
        }

        // Людей у приміщенні немає — механізм вимикається незалежно від освітленості
        if (Actuator.IsOn && !allowed)
        {
            Actuator.TurnOff();
            return "у приміщенні немає руху";
        }

        if (Actuator.IsOn && ShouldTurnOff(value))
        {
            Actuator.TurnOff();
            return $"{ControlSensor.Name} = {Math.Round(value, 1)} {ControlSensor.Unit}, " +
                   $"повернулося до норми ({OffLevel})";
        }

        return null;
    }

    // Ручне керування: механізм виконує команду, правило гістерезису призупиняється
    public void SetManual(bool turnOn, string user)
    {
        Mode = ControlMode.Manual;

        if (turnOn && !Actuator.IsOn)
        {
            Actuator.TurnOn();
        }
        else if (!turnOn && Actuator.IsOn)
        {
            Actuator.TurnOff();
        }

        NeedsPublish = true;
        _pendingReason = $"ручне керування ({user}): {(turnOn ? "увімкнено" : "вимкнено")}";
    }

    // Повернення до автоматичного режиму; наступна перевірка правила може змінити стан
    public void SetAuto(string user)
    {
        Mode = ControlMode.Auto;
        NeedsPublish = true;
        _pendingReason = $"автоматичний режим ({user})";
    }

    // Зміна уставок із перевіркою діапазону та узгодженості рівнів
    public bool TrySetLevels(double onLevel, double offLevel, string user, out string error)
    {
        if (double.IsNaN(onLevel) || double.IsNaN(offLevel) ||
            double.IsInfinity(onLevel) || double.IsInfinity(offLevel))
        {
            error = "некоректні числові значення";
            return false;
        }

        if (onLevel < RangeMin || onLevel > RangeMax || offLevel < RangeMin || offLevel > RangeMax)
        {
            error = $"значення мають бути в межах {RangeMin}…{RangeMax}";
            return false;
        }

        bool consistent = OnWhenAbove ? onLevel > offLevel : onLevel < offLevel;
        if (!consistent)
        {
            error = OnWhenAbove
                ? "рівень вмикання має бути вищим за рівень вимикання"
                : "рівень вмикання має бути нижчим за рівень вимикання";
            return false;
        }

        OnLevel = onLevel;
        OffLevel = offLevel;
        NeedsPublish = true;
        _pendingReason = $"уставки змінено ({user}): вмикання {onLevel}, вимикання {offLevel}";
        error = "";
        return true;
    }

    // Причина, накопичена командами; читається один раз і скидається
    public string? TakePendingReason()
    {
        string? reason = _pendingReason;
        _pendingReason = null;
        return reason;
    }

    public void MarkPublished(bool state)
    {
        PublishedState = state;
        NeedsPublish = false;
    }

    private bool ShouldTurnOn(double value) =>
        OnWhenAbove ? value >= OnLevel : value <= OnLevel;

    private bool ShouldTurnOff(double value) =>
        OnWhenAbove ? value <= OffLevel : value >= OffLevel;
}
