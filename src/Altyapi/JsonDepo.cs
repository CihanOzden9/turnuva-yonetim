using System.Text.Encodings.Web;
using System.Text.Json;
using Cekirdek;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Altyapi;

// IDepo<T>'nin dosya sürümü: her tip kendi JSON dosyasında durur
// (Rezervasyon → veri/Rezervasyon.json). Kayıt tipleriniz record olursa
// System.Text.Json onları kurucularıyla okur.
//
// Güvenli yazma: kayıtlar önce geçici dosyaya yazılır, bitince asıl dosyanın üstüne taşınır.
// Yazma ortasında iptal edilse ya da program kapansa eski dosya bozulmaz. Okuma ve yazma
// bir kilitle sıraya girer; iki yazma aynı geçici dosyada çakışmaz.
public sealed class JsonDepo<T> : IDepo<T>, IDisposable
{
    private readonly SemaphoreSlim _kilit = new(1, 1);

    private static readonly JsonSerializerOptions Secenekler = new()
    {
        WriteIndented = true,
        // Türkçe karakterler dosyada ı gibi değil, ı olarak dursun
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly string _klasor;
    private readonly string _dosya;
    private readonly ILogger<JsonDepo<T>> _gunluk;

    public JsonDepo(IOptions<DepoAyarlari> ayarlar, ILogger<JsonDepo<T>> gunluk)
    {
        ArgumentNullException.ThrowIfNull(ayarlar);
        _klasor = DepoYolu.Coz(ayarlar.Value.Klasor, AppContext.BaseDirectory);
        _dosya = Path.Combine(_klasor, $"{typeof(T).Name}.json");
        _gunluk = gunluk;
    }

    public async Task<IReadOnlyList<T>> OkuAsync(CancellationToken iptal = default)
    {
        await _kilit.WaitAsync(iptal);
        try
        {
            if (!File.Exists(_dosya))
            {
                _gunluk.LogInformation("{Dosya} henüz yok; boş liste dönülüyor", _dosya);
                return [];
            }

            await using var akis = File.OpenRead(_dosya);
            var ogeler = await JsonSerializer.DeserializeAsync<List<T>>(akis, Secenekler, iptal);
            return ogeler ?? [];
        }
        finally
        {
            _kilit.Release();
        }
    }

    public async Task YazAsync(IReadOnlyList<T> ogeler, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(ogeler);

        await _kilit.WaitAsync(iptal);
        try
        {
            Directory.CreateDirectory(_klasor);
            string gecici = _dosya + ".tmp";

            try
            {
                await using (var akis = File.Create(gecici))
                {
                    await JsonSerializer.SerializeAsync(akis, ogeler, Secenekler, iptal);
                }

                // Aynı klasörde taşıma tek adımdır: dosya ya eski ya yeni halindedir
                File.Move(gecici, _dosya, overwrite: true);
            }
            catch
            {
                File.Delete(gecici);   // yarım kalan geçici dosyayı bırakma
                throw;
            }

            _gunluk.LogInformation("{Sayi} kayıt {Dosya} dosyasına yazıldı", ogeler.Count, _dosya);
        }
        finally
        {
            _kilit.Release();
        }
    }

    public void Dispose() => _kilit.Dispose();
}
