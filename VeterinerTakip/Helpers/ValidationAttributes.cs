using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerTakip.Helpers;

// Kendi doğrulama özniteliklerimiz. Her biri hem sunucuda (IsValid) hem tarayıcıda (data-val-* + wwwroot/js/validation-rules.js) çalışır.

// Tarih bugünden ileri olamaz (ör. doğum tarihi, aşının yapıldığı tarih)
public class NotInFutureAttribute : ValidationAttribute, IClientModelValidator
{
    public NotInFutureAttribute() : base("{0} gelecekte olamaz.") { }

    public override bool IsValid(object? value) =>
        value is not DateOnly date || date <= DateOnly.FromDateTime(DateTime.Today);

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes["data-val"] = "true";
        context.Attributes["data-val-notinfuture"] = FormatErrorMessage(context.ModelMetadata.GetDisplayName());
        context.Attributes["data-val-notinfuture-max"] = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}

// Tarih bugünden önce olamaz (ör. randevu günü)
public class NotInPastAttribute : ValidationAttribute, IClientModelValidator
{
    public NotInPastAttribute() : base("{0} geçmiş bir gün olamaz.") { }

    public override bool IsValid(object? value) =>
        value is not DateOnly date || date >= DateOnly.FromDateTime(DateTime.Today);

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes["data-val"] = "true";
        context.Attributes["data-val-notinpast"] = FormatErrorMessage(context.ModelMetadata.GetDisplayName());
        context.Attributes["data-val-notinpast-min"] = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}

// Tarih, aynı formdaki başka bir tarihten sonra olmalı (ör. sonraki doz > yapıldığı tarih)
public class DateAfterAttribute : ValidationAttribute, IClientModelValidator
{
    public string OtherProperty { get; }

    public DateAfterAttribute(string otherProperty) : base("{0}, {1} tarihinden sonra olmalıdır.")
    {
        OtherProperty = otherProperty;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is not DateOnly date)
            return ValidationResult.Success;
        var other = context.ObjectType.GetProperty(OtherProperty)?.GetValue(context.ObjectInstance);
        if (other is DateOnly otherDate && date <= otherDate)
            return new ValidationResult(FormatErrorMessage(context.DisplayName, OtherDisplayName(context.ObjectType)), new[] { context.MemberName! });
        return ValidationResult.Success;
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes["data-val"] = "true";
        context.Attributes["data-val-dateafter"] = FormatErrorMessage(context.ModelMetadata.GetDisplayName(),
            OtherDisplayName(context.ModelMetadata.ContainerType!));
        context.Attributes["data-val-dateafter-other"] = OtherProperty;
    }

    private string FormatErrorMessage(string name, string otherName) =>
        string.Format(CultureInfo.CurrentCulture, ErrorMessageString, name, otherName);

    private string OtherDisplayName(Type type) =>
        type.GetProperty(OtherProperty)?.GetCustomAttributes(typeof(DisplayAttribute), false)
            .OfType<DisplayAttribute>().FirstOrDefault()?.Name ?? OtherProperty;
}

// Yüklenen dosya izin verilen bir resim türünde ve boyut sınırının altında olmalı
public class AllowedImageAttribute : ValidationAttribute, IClientModelValidator
{
    public long MaxBytes { get; }
    public string[] Extensions { get; }

    public AllowedImageAttribute(long maxBytes, params string[] extensions)
        : base("Sadece {1} uzantılı ve en fazla {2} MB fotoğraf yüklenebilir.")
    {
        MaxBytes = maxBytes;
        Extensions = extensions;
    }

    public override string FormatErrorMessage(string name) =>
        string.Format(CultureInfo.CurrentCulture, ErrorMessageString, name,
            string.Join(", ", Extensions.Select(e => e.TrimStart('.').ToUpperInvariant()).Distinct()), MaxBytes / (1024 * 1024));

    public override bool IsValid(object? value)
    {
        if (value is not IFormFile file)
            return true;
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        return Extensions.Contains(ext) && file.Length > 0 && file.Length <= MaxBytes;
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes["data-val"] = "true";
        context.Attributes["data-val-image"] = FormatErrorMessage(context.ModelMetadata.GetDisplayName());
        context.Attributes["data-val-image-maxbytes"] = MaxBytes.ToString(CultureInfo.InvariantCulture);
        context.Attributes["data-val-image-extensions"] = string.Join(",", Extensions);
        context.Attributes["accept"] = string.Join(",", Extensions);
    }
}
