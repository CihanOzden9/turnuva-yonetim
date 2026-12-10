using Microsoft.Extensions.Logging;

namespace Cekirdek;

// Takım ekleme ve listeleme kuralları. Depoya arayüz üzerinden bağlıdır;
// testlerde bellekte duran sahte bir depo verilebilir.
public sealed class TakimServisi(IDepo<Takim> depo, ILogger<TakimServisi> gunluk)
{
    public const int EnDusukGuc = 1;
    public const int EnYuksekGuc = 100;

    public async Task<Sonuc<Takim>> EkleAsync(Takim takim, CancellationToken iptal = default)
    {
        // Yanlış argüman: programcı hatası → istisna
        ArgumentNullException.ThrowIfNull(takim);

        // Olağan başarısızlıklar: kullanıcı girdisi → Sonuc
        if (string.IsNullOrWhiteSpace(takim.Ad))
            return new Hatali<Takim>("Takım adı boş olamaz.");

        if (takim.Guc is < EnDusukGuc or > EnYuksekGuc)
            return new Hatali<Takim>($"Güç {EnDusukGuc} ile {EnYuksekGuc} arasında olmalı.");

        var takimlar = await depo.OkuAsync(iptal);

        if (takimlar.Any(t => string.Equals(t.Ad, takim.Ad, StringComparison.OrdinalIgnoreCase)))
            return new Hatali<Takim>($"'{takim.Ad}' adında bir takım zaten var.");

        await depo.YazAsync([.. takimlar, takim], iptal);
        gunluk.LogInformation("Takım eklendi: {Ad} ({Ulke}, güç {Guc})", takim.Ad, takim.Ulke, takim.Guc);

        return new Basarili<Takim>(takim);
    }

    public Task<IReadOnlyList<Takim>> ListeleAsync(CancellationToken iptal = default)
        => depo.OkuAsync(iptal);
}
