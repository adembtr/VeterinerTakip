namespace VeterinerTakip.Models;

// Hata durum sayfası (404, 400, 413 ...) için gösterilecek Türkçe başlık ve açıklama
public class StatusPageViewModel
{
    public int Code { get; set; }
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
}
