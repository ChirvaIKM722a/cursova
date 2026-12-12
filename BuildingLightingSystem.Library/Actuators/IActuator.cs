namespace BuildingLightingSystem.Actuators;

/// <summary>Спільний інтерфейс виконавчих механізмів, щоб одне правило керувало будь-яким із них.</summary>
public interface IActuator
{
    bool IsOn { get; }
    void TurnOn();
    void TurnOff();
}
