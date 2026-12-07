using System.ComponentModel.DataAnnotations;

namespace VeterinerTakip.Models;

public enum PetGender
{
    [Display(Name = "Bilinmiyor")] Unknown,
    [Display(Name = "Erkek")] Male,
    [Display(Name = "Dişi")] Female
}
