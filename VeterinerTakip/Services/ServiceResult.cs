namespace VeterinerTakip.Services;

public enum ResultStatus
{
    Success,
    ValidationError, // kullanıcı girdisi bir iş kuralını bozuyor (MVC: form hatası, API: 400)
    NotFound,        // kayıt yok (API: 404)
    Conflict,        // işlem mevcut verilerle çelişiyor, ör. randevusu olan hekim silinemez (API: 409)
    Forbidden        // kaydı görebiliyor ama bu işlemi yapamaz, ör. veteriner üyenin randevusunu iptal edemez (API: 403)
}

// Servis katmanının döndürdüğü küçük sonuç tipi. MVC, REST API ve MCP aynı sonucu kendi biçimine çevirir.
public class ServiceResult
{
    public ResultStatus Status { get; init; }
    public string? Message { get; init; }
    // Hata belirli bir form alanına aitse alanın adı (ör. "Name"); null ise genel hata
    public string? Field { get; init; }

    public bool Succeeded => Status == ResultStatus.Success;

    public static ServiceResult Ok(string? message = null) =>
        new() { Status = ResultStatus.Success, Message = message };

    public static ServiceResult Invalid(string message, string? field = null) =>
        new() { Status = ResultStatus.ValidationError, Message = message, Field = field };

    public static ServiceResult NotFound(string message = "Kayıt bulunamadı.") =>
        new() { Status = ResultStatus.NotFound, Message = message };

    public static ServiceResult Conflict(string message) =>
        new() { Status = ResultStatus.Conflict, Message = message };

    public static ServiceResult Forbidden(string message = "Bu işlem için yetkiniz yok.") =>
        new() { Status = ResultStatus.Forbidden, Message = message };
}

// Başarılı olduğunda bir değer (ör. oluşturulan kayıt) de döndüren sürüm
public class ServiceResult<T> : ServiceResult
{
    public T? Value { get; init; }

    public static ServiceResult<T> Ok(T value, string? message = null) =>
        new() { Status = ResultStatus.Success, Value = value, Message = message };

    public static new ServiceResult<T> Invalid(string message, string? field = null) =>
        new() { Status = ResultStatus.ValidationError, Message = message, Field = field };

    public static new ServiceResult<T> NotFound(string message = "Kayıt bulunamadı.") =>
        new() { Status = ResultStatus.NotFound, Message = message };

    public static new ServiceResult<T> Conflict(string message) =>
        new() { Status = ResultStatus.Conflict, Message = message };

    public static new ServiceResult<T> Forbidden(string message = "Bu işlem için yetkiniz yok.") =>
        new() { Status = ResultStatus.Forbidden, Message = message };

    // Başka bir işlemden gelen hatayı aynen aktarır
    public static ServiceResult<T> From(ServiceResult failure) =>
        new() { Status = failure.Status, Message = failure.Message, Field = failure.Field };
}
