using LightingScada.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LightingScada.Controllers;

[Authorize(Policy = "CanConfigure")]
public class SettingsController : Controller
{
    private readonly AlarmSettingsService _alarms;

    public SettingsController(AlarmSettingsService alarms)
    {
        _alarms = alarms;
    }

    public IActionResult Index()
    {
        return View(_alarms.GetAll());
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
