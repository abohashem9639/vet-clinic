namespace VetClinic.Services;

/// <summary>
/// Servis katmanı işlemlerinin sonucu. Hata durumunda kullanıcıya gösterilecek Türkçe mesajı taşır.
/// MVC sayfaları bunu ModelState hatasına, REST API 400/404 cevabına, MCP aracı açıklamaya dönüştürür.
/// </summary>
public class OperationResult
{
    public bool Succeeded { get; protected init; }
    public string? Error { get; protected init; }
    public bool NotFound { get; protected init; }

    public static OperationResult Ok() => new() { Succeeded = true };
    public static OperationResult Fail(string error) => new() { Error = error };
    public static OperationResult Missing(string error = "Kayıt bulunamadı.") => new() { Error = error, NotFound = true };
}

public class OperationResult<T> : OperationResult
{
    public T? Value { get; private init; }

    public static OperationResult<T> Ok(T value) => new() { Succeeded = true, Value = value };
    public new static OperationResult<T> Fail(string error) => new() { Error = error };
    public new static OperationResult<T> Missing(string error = "Kayıt bulunamadı.") => new() { Error = error, NotFound = true };
}
