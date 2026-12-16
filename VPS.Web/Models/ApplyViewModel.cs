using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using VPS.Web.Services;

namespace VPS.Web.Models;

public class ApplyViewModel : IValidatableObject
{
    [Display(Name = "Тип заявителя")]
    public string ApplicantType { get; set; } = Models.ApplicantTypes.Individual;

    [Required(ErrorMessage = "Укажите ФИО или название организации")]
    [StringLength(200, ErrorMessage = "Не более {1} символов")]
    [Display(Name = "ФИО / название организации")]
    public string ApplicantName { get; set; } = "";

    [StringLength(150, ErrorMessage = "Не более {1} символов")]
    [Display(Name = "Контактное лицо")]
    public string? ContactPerson { get; set; }

    [Required(ErrorMessage = "Укажите телефон")]
    [Display(Name = "Телефон")]
    public string Phone { get; set; } = "";

    [EmailAddress(ErrorMessage = "Некорректный адрес e-mail")]
    [StringLength(150, ErrorMessage = "Не более {1} символов")]
    [Display(Name = "E-mail (необязательно)")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Укажите адрес объекта")]
    [StringLength(300, ErrorMessage = "Не более {1} символов")]
    [Display(Name = "Адрес объекта")]
    public string ObjectAddress { get; set; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Выберите вид работ")]
    [Display(Name = "Вид работ")]
    public int WorkTypeId { get; set; }

    [StringLength(1000, ErrorMessage = "Не более {1} символов")]
    [Display(Name = "Комментарий (необязательно)")]
    public string? Comment { get; set; }

    [BindNever, ValidateNever]
    public IEnumerable<SelectListItem> WorkTypes { get; set; } = Array.Empty<SelectListItem>();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Models.ApplicantTypes.All.Contains(ApplicantType))
            yield return new ValidationResult("Выберите тип заявителя", new[] { nameof(ApplicantType) });

        if (ApplicantType == Models.ApplicantTypes.Legal && string.IsNullOrWhiteSpace(ContactPerson))
            yield return new ValidationResult("Укажите контактное лицо", new[] { nameof(ContactPerson) });

        if (!string.IsNullOrWhiteSpace(Phone) && !PhoneHelper.TryNormalize(Phone, out _))
            yield return new ValidationResult(
                "Введите телефон в формате +7 (900) 555-01-01", new[] { nameof(Phone) });
    }
}