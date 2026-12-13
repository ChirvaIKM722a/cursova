using LightingScada.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BuildingLightingSystem.Entities;

namespace LightingScada.Controllers;

/// <summary>Команди керування: режим і ручне керування механізмами, уставки, сценарії симулятора.</summary>
[Authorize]
public class ControlController : Controller
{
    private static readonly string[] LightScenarios = { "normal", "dark", "bright" };
    private static readonly string[] MotionScenarios = { "auto", "present", "absent" };

    private readonly MqttCommandPublisher _publisher;

    public ControlController(MqttCommandPublisher publisher)
    {
        _publisher = publisher;
    }

    // Ручне керування та перемикання режиму (AJAX з мнемосхеми)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanControl")]
    public async Task<IActionResult> SetMode(string actuator, string mode, bool isOn)
    {
        ControlledActuator? target = ControlCatalog.Find(actuator);
        if (target is null)
        {
            return BadRequest(new { ok = false, message = "Невідомий механізм." });
        }

        if (mode != "auto" && mode != "manual")
        {
            return BadRequest(new { ok = false, message = "Невідомий режим." });
        }

        string user = User.Identity?.Name ?? "unknown";
        object payload = mode == "manual"
            ? new { mode, isOn, user }
            : new { mode, user };

        bool sent = await _publisher.PublishAsync(target.CommandTopic, payload);
        if (!sent)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { ok = false, message = "Брокер MQTT недоступний, команду не надіслано." });
        }

        string text = mode == "auto"
            ? "увімкнено автоматичний режим"
            : (isOn ? "ручне увімкнення" : "ручне вимкнення");
        return Json(new { ok = true, message = $"{target.Name}: {text}." });
    }

    // Зміна уставок правила (форма на сторінці налаштувань)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanConfigure")]
    public async Task<IActionResult> SetSetpoints(string actuator, int onLevel, int offLevel)
    {
        ControlledActuator? target = ControlCatalog.Find(actuator);
        if (target is null)
        {
            TempData["Message"] = "Невідомий механізм.";
            return RedirectToAction("Index", "Settings");
        }

        if (onLevel < target.RangeMin || onLevel > target.RangeMax ||
            offLevel < target.RangeMin || offLevel > target.RangeMax)
        {
            TempData["Message"] = $"Значення мають бути в межах {target.RangeMin}…{target.RangeMax}.";
            return RedirectToAction("Index", "Settings");
        }

        bool consistent = target.OnWhenAbove ? onLevel > offLevel : onLevel < offLevel;
        if (!consistent)
        {
            TempData["Message"] = target.OnWhenAbove
                ? "Рівень вмикання має бути вищим за рівень вимикання."
                : "Рівень вмикання має бути нижчим за рівень вимикання (гістерезис).";
            return RedirectToAction("Index", "Settings");
        }

        string user = User.Identity?.Name ?? "unknown";
        bool sent = await _publisher.PublishAsync(target.CommandTopic, new { onLevel, offLevel, user });

        TempData["Message"] = sent
            ? $"{target.Name}: уставки {onLevel} / {offLevel} надіслано симулятору."
            : "Брокер MQTT недоступний, уставки не надіслано.";
        return RedirectToAction("Index", "Settings");
    }

    // Сценарій симулятора: нормальний або аварійний режим датчиків
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanConfigure")]
    public async Task<IActionResult> SetScenario(string light, string motion)
    {
        if (!LightScenarios.Contains(light) || !MotionScenarios.Contains(motion))
        {
            TempData["Message"] = "Невідомий сценарій.";
            return RedirectToAction("Index", "Settings");
        }

        string user = User.Identity?.Name ?? "unknown";
        bool sent = await _publisher.PublishAsync(Topics.ScenarioCommand, new { light, motion, user });

        TempData["Message"] = sent
            ? $"Сценарій надіслано: світло — {light}, рух — {motion}."
            : "Брокер MQTT недоступний, сценарій не надіслано.";
        return RedirectToAction("Index", "Settings");
    }
}
