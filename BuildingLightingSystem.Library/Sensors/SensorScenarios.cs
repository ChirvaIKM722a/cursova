namespace BuildingLightingSystem.Sensors;

/// <summary>Сценарій імітації датчика освітленості.</summary>
public enum LightScenario
{
    Normal,   // випадкове блукання навколо поточного значення
    Dark,     // темно: значення прямує до ~60 лк
    Bright    // дуже світло: значення прямує до ~800 лк (аварія за перевищення порога)
}

/// <summary>Сценарій імітації датчика руху.</summary>
public enum MotionScenario
{
    Auto,     // випадкові зміни
    Present,  // рух є завжди
    Absent    // руху немає
}
