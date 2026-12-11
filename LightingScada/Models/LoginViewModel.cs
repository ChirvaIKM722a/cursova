using System.ComponentModel.DataAnnotations;

namespace LightingScada.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "Вкажіть логін (email)")]
    [Display(Name = "Логін (email)")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть пароль")]
    [DataType(DataType.Password)]
    [Display(Name = "Пароль")]
    public string Password { get; set; } = "";

    [Display(Name = "Запам'ятати мене")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}
