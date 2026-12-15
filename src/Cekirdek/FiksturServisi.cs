using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cekirdek;

// Lig aşaması fikstürü: her takım MacSayisi farklı rakiple oynar,
// yarısı evinde yarısı deplasmanda.
public sealed class FiksturServisi(
    IDepo<Takim> takimDeposu,
    IDepo<Mac> macDeposu,
    IOptions<TurnuvaAyarlari> ayarlar,
    ILogger<FiksturServisi> gunluk)
{
    public async Task<Sonuc<IReadOnlyList<Mac>>> OlusturAsync(CancellationToken iptal = default)
    {
        var ayar = ayarlar.Value;

        var takimOkuma = takimDeposu.OkuAsync(iptal);
        var macOkuma = macDeposu.OkuAsync(iptal);
        await Task.WhenAll(takimOkuma, macOkuma);
        var takimlar = await takimOkuma;
        var mevcutMaclar = await macOkuma;

        // Yanlış durum: fikstür bir kez kurulur
        if (mevcutMaclar.Count > 0)
            throw new InvalidOperationException("Fikstür zaten oluşturulmuş.");

        // Olağan başarısızlıklar
        if (ayar.MacSayisi <= 0 || ayar.MacSayisi % 2 != 0)
            return new Hatali<IReadOnlyList<Mac>>("Maç sayısı pozitif ve çift olmalı (yarısı evde, yarısı deplasmanda).");

        if (ayar.MacSayisi >= ayar.TakimSayisi)
            return new Hatali<IReadOnlyList<Mac>>("Maç sayısı, takım sayısından küçük olmalı; yoksa farklı rakip yetmez.");

        if (takimlar.Count != ayar.TakimSayisi)
            return new Hatali<IReadOnlyList<Mac>>($"{ayar.TakimSayisi} takım gerekli, {takimlar.Count} takım var.");

        var maclar = Eslestir(takimlar, ayar.MacSayisi);
        await macDeposu.YazAsync(maclar, iptal);
        gunluk.LogInformation("Fikstür oluşturuldu: {TakimSayisi} takım, {MacSayisi} maç", takimlar.Count, maclar.Count);

        return new Basarili<IReadOnlyList<Mac>>(maclar);
    }

    // Takımlar bir halkada dizilir; her takım kendinden sonraki MacSayisi/2 takıma
    // ev sahibi olur. Böylece herkes MacSayisi farklı rakiple oynar, aynı eşleşme
    // iki kez çıkmaz.
    private static List<Mac> Eslestir(IReadOnlyList<Takim> takimlar, int macSayisi)
    {
        int n = takimlar.Count;
        var doluHaftalar = takimlar.ToDictionary(t => t.Ad, _ => new HashSet<int>());
        var maclar = new List<Mac>(n * macSayisi / 2);

        for (int uzaklik = 1; uzaklik <= macSayisi / 2; uzaklik++)
        {
            for (int i = 0; i < n; i++)
            {
                string ev = takimlar[i].Ad;
                string dep = takimlar[(i + uzaklik) % n].Ad;

                // Takım aynı haftada iki maça çıkmasın: ikisinin de boş olduğu ilk hafta
                int hafta = 1;
                while (doluHaftalar[ev].Contains(hafta) || doluHaftalar[dep].Contains(hafta))
                    hafta++;
                doluHaftalar[ev].Add(hafta);
                doluHaftalar[dep].Add(hafta);

                maclar.Add(new Mac(maclar.Count + 1, ev, dep, null, null, hafta));
            }
        }

        return maclar;
    }
}
