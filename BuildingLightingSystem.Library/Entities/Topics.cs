namespace BuildingLightingSystem.Entities;

/// <summary>Спільні MQTT-теми симулятора та вебзастосунку.</summary>
public static class Topics
{
    // Телеметрія датчиків
    public const string SensorLight = "lighting/1/sensors/room1/light";
    public const string SensorMotion = "lighting/1/sensors/room1/motion";

    // Стан виконавчих механізмів (симулятор → веб, retain)
    public const string LightingState = "lighting/1/actuators/lighting/state";
    public const string DimmerState = "lighting/1/actuators/dimmer/state";

    // Команди керування (веб → симулятор)
    public const string LightingCommand = "lighting/1/commands/lighting";
    public const string DimmerCommand = "lighting/1/commands/dimmer";
    public const string ScenarioCommand = "lighting/1/commands/scenario";
    public const string CommandFilter = "lighting/1/commands/#";
}
