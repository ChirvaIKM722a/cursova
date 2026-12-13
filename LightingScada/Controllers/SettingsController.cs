using BuildingLightingSystem.Entities;
using LightingScada.Models;
using LightingScada.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LightingScada.Controllers;

[Authorize(Policy = "CanConfigure")]
public class SettingsController : Controller
{
    private readonly AlarmSettingsService _alarms;
    private readonly ActuatorStateCache _actuatorCache;

    public SettingsController(AlarmSettingsService alarms, ActuatorStateCache actuatorCache)
    {
        _alarms = alarms;
        _actuatorCache = actuatorCache;
    }

    public IActionResult Index()
    {
        List<ActuatorState> states = _actuatorCache.GetAll();
        List<SetpointRow> rows = new List<SetpointRow>();

        foreach (ControlledActuator actuator in ControlCatalog.All)
        {
            ActuatorState? state = states.FirstOrDefault(s => s.Topic == actuator.StateTopic);

            rows.Add(new SetpointRow
            {
                Key = actuator.Key,
                Name = actuator.Name,
                OnLevel = state is null ? null : (int)Math.Round(state.OnLevel),
                OffLevel = state is null ? null : (int)Math.Round(state.OffLevel),
                Mode = state?.Mode ?? "—",
                RangeMin = actuator.RangeMin,
                RangeMax = actuator.RangeMax,
                OnWhenAbove = actuator.OnWhenAbove
            });
        }

        SettingsViewModel model = new SettingsViewModel
        {
            Limits = _alarms.GetAll(),
            Setpoints = rows
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateMax(string topic, int max)
    {
        if (!_alarms.UpdateMax(topic, max))
        {
            TempData["Message"] = "Поріг поза допустимим діапазоном або датчик не знайдено.";
            return RedirectToAction("Index");
        }

        TempData["Message"] = "Поріг збережено, користувач: " + User.Identity?.Name;
        return RedirectToAction("Index");
    }
}
