using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace YMH219_Chatbot;

public class ChatHatasi : Exception
{
    public ChatHatasi(string mesaj) : base(mesaj) { }
}

public class ChatServisi
{
    // Model çalışmazsa sadece bu satırı değiştir (ör. "gemini-3-flash-preview")
    private const string ModelAdi = "gemini-3.5-flash";
    private const string Adres =
        "https://generativelanguage.googleapis.com/v1beta/models/" + ModelAdi + ":generateContent";

    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(60) };
    private readonly string _apiAnahtari;
    private readonly List<Mesaj> _gecmis = new();

    public string SistemTalimati { get; set; } =
        "Sen yardımcı bir ders asistanısın. Türkçe, kısa ve net cevap ver.";

    public IReadOnlyList<Mesaj> Gecmis => _gecmis;

    public ChatServisi(string apiAnahtari)
    {
        _apiAnahtari = apiAnahtari;
    }

    // Anahtar önce ortam değişkeninden, yoksa apikey.txt dosyasından okunur
    public static string? AnahtariOku()
    {
        var env = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (!string.IsNullOrWhiteSpace(env)) return env.Trim();

        var yol = Path.Combine(AppContext.BaseDirectory, "apikey.txt");
        if (File.Exists(yol))
        {
            var metin = File.ReadAllText(yol).Trim();
            if (metin.Length > 0) return metin;
        }
        return null;
    }

    public void GecmisiTemizle() => _gecmis.Clear();

    public async Task<string> MesajGonderAsync(string kullaniciMesaji)
    {
        _gecmis.Add(new Mesaj("user", kullaniciMesaji));
        try
        {
            var istek = new
            {
                systemInstruction = new { parts = new[] { new { text = SistemTalimati } } },
                contents = _gecmis.Select(m => new
                {
                    role = m.Rol,
                    parts = new[] { new { text = m.Metin } }
                })
            };

            using var mesaj = new HttpRequestMessage(HttpMethod.Post, Adres);
            mesaj.Headers.Add("x-goog-api-key", _apiAnahtari);
            mesaj.Content = new StringContent(
                JsonSerializer.Serialize(istek), Encoding.UTF8, "application/json");

            using var yanit = await _http.SendAsync(mesaj);
            var govde = await yanit.Content.ReadAsStringAsync();

            if (!yanit.IsSuccessStatusCode)
                throw new ChatHatasi($"Servis hata döndürdü ({(int)yanit.StatusCode}). " +
                                     "API anahtarını ve model adını kontrol et.");

            using var belge = JsonDocument.Parse(govde);
            var cevap = belge.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString() ?? "";

            _gecmis.Add(new Mesaj("model", cevap));
            return cevap;
        }
        catch (ChatHatasi)
        {
            _gecmis.RemoveAt(_gecmis.Count - 1); // başarısız mesajı geçmişten çıkar
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _gecmis.RemoveAt(_gecmis.Count - 1);
            throw new ChatHatasi("Servise ulaşılamadı. İnternet bağlantını kontrol et.");
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            _gecmis.RemoveAt(_gecmis.Count - 1);
            throw new ChatHatasi("Servisten beklenmeyen bir yanıt geldi.");
        }
    }
}