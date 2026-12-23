using Microsoft.Extensions.Logging;

namespace Cekirdek;

// Takım ekleme ve listeleme kuralları. Depoya arayüz üzerinden bağlıdır;
// testlerde bellekte duran sahte bir depo verilebilir.
//
// Eşzamanlılık (12. hafta): ekleme "oku, kontrol et, yaz" adımlarından oluşur.
// İki çağrı aynı anda girerse ikisi de eski listeyi okuyup birbirinin takımını
// ezebilirdi (kayıp güncelleme). Kilit, bu üç adımı tek seferde yaptırır.
public sealed class TakimServisi(IDepo<Takim> depo, ILogger<TakimServisi> gunluk) : IDisposable
{
    public const int EnDusukGuc = 1;
    public const int EnYuksekGuc = 100;

    private readonly SemaphoreSlim _kilit = new(1, 1);

    public async Task<Sonuc<Takim>> EkleAsync(Takim takim, CancellationToken iptal = default)
    {
        // Yanlış argüman: programcı hatası → istisna
        ArgumentNullException.ThrowIfNull(takim);

        // Olağan başarısızlıklar: kullanıcı girdisi → Sonuc
        if (Dogrula(takim) is { } hata)
            return new Hatali<Takim>(hata);

        await _kilit.WaitAsync(iptal);
        try
        {
            var takimlar = await depo.OkuAsync(iptal);

            if (AdVarMi(takimlar, takim.Ad))
                return new Hatali<Takim>($"'{takim.Ad}' adında bir takım zaten var.");

            await depo.YazAsync([.. takimlar, takim], iptal);
        }
        finally
        {
            _kilit.Release();
        }

        gunluk.LogInformation("Takım eklendi: {Ad} ({Ulke}, güç {Guc})", takim.Ad, takim.Ulke, takim.Guc);
        return new Basarili<Takim>(takim);
    }

    // Hepsi ya da hiçbiri: tek bir takım bile geçersizse ya da adı çakışıyorsa
    // hiçbiri eklenmez. Depo tek seferde yazılır. Başarılı olursa eklenen sayıyı döner.
    public async Task<Sonuc<int>> TopluEkleAsync(IReadOnlyList<Takim> yeniTakimlar, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(yeniTakimlar);
        foreach (var takim in yeniTakimlar)
            ArgumentNullException.ThrowIfNull(takim);

        if (yeniTakimlar.Count == 0)
            return new Hatali<int>("Eklenecek takım yok.");

        foreach (var takim in yeniTakimlar)
        {
            if (Dogrula(takim) is { } hata)
                return new Hatali<int>($"'{takim.Ad}': {hata}");
        }

        var tekrar = yeniTakimlar
            .GroupBy(t => t.Ad, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(g => g.Count() > 1);
        if (tekrar is not null)
            return new Hatali<int>($"Listede '{tekrar.Key}' adı birden fazla geçiyor.");

        await _kilit.WaitAsync(iptal);
        try
        {
            var takimlar = await depo.OkuAsync(iptal);

            var cakisan = yeniTakimlar.FirstOrDefault(t => AdVarMi(takimlar, t.Ad));
            if (cakisan is not null)
                return new Hatali<int>($"'{cakisan.Ad}' adında bir takım zaten var.");

            await depo.YazAsync([.. takimlar, .. yeniTakimlar], iptal);
        }
        finally
        {
            _kilit.Release();
        }

        gunluk.LogInformation("{Sayi} takım toplu eklendi", yeniTakimlar.Count);
        return new Basarili<int>(yeniTakimlar.Count);
    }

    public Task<IReadOnlyList<Takim>> ListeleAsync(CancellationToken iptal = default)
        => depo.OkuAsync(iptal);

    public void Dispose() => _kilit.Dispose();

    // Geçerliyse null, değilse nedenini döner
    private static string? Dogrula(Takim takim)
    {
        if (string.IsNullOrWhiteSpace(takim.Ad))
            return "Takım adı boş olamaz.";

        if (takim.Guc is < EnDusukGuc or > EnYuksekGuc)
            return $"Güç {EnDusukGuc} ile {EnYuksekGuc} arasında olmalı.";

        return null;
    }

    private static bool AdVarMi(IReadOnlyList<Takim> takimlar, string ad)
        => takimlar.Any(t => string.Equals(t.Ad, ad, StringComparison.OrdinalIgnoreCase));
}
