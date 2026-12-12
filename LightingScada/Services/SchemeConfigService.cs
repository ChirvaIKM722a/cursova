using BuildingLightingSystem.Entities;

namespace LightingScada.Services;

/// <summary>Опис виконавчих механізмів на мнемосхемі: де і як малювати картки.</summary>
public class SchemeConfigService
{
    // Координати — в одиницях SVG (viewBox 760×440), картки стоять між індикаторами внизу схеми
    private readonly List<ActuatorView> _actuators = new()
    {
        new ActuatorView
        {
            Name = "Освітлення", Topic = "lighting/1/actuators/lighting/state",
            Kind = "lamp", X = 260, Y = 252
        },
        new ActuatorView
        {
            Name = "Димер", Topic = "lighting/1/actuators/dimmer/state",
            Kind = "dimmer", X = 260, Y = 322
        }
    };

    public IReadOnlyList<ActuatorView> GetActuators() => _actuators;
}
