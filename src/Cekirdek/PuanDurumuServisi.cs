using Microsoft.Extensions.Options;

namespace Cekirdek;

// Puan tablosunu oynanmış maçlardan hesaplar. Sıralama ölçütleri yalnızca
// burada durur: puan, averaj, atılan gol; hepsi eşitse takım adı.
public sealed class PuanDurumuServisi(
    IDepo<Takim> takimDeposu,
    IDepo<Mac> macDeposu,
    MacServisi macServisi,
    IOptions<TurnuvaAyarlari> ayarlar)
{
    public async Task<IReadOnlyList<PuanSatiri>> HesaplaAsync(CancellationToken iptal = default)
    {
        var takimOkuma = takimDeposu.OkuAsync(iptal);
        var macOkuma = macDeposu.OkuAsync(iptal);
        await Task.WhenAll(takimOkuma, macOkuma);
        var takimlar = await takimOkuma;
        var oynananlar = (await macOkuma).Where(m => m.Oynandi).ToList();

        return [.. takimlar
            .Select(t => SatirHesapla(t, oynananlar))
            .OrderByDescending(s => s.Puan)
            .ThenByDescending(s => s.Averaj)
            .ThenByDescending(s => s.AG)
            .ThenBy(s => s.Takim.Ad, StringComparer.Ordinal)];
    }

    // Sıra 1'den başlar. Sınırlar ayarlardan gelir.
    public TurDurumu DurumBelirle(int sira)
    {
        var ayar = ayarlar.Value;

        return sira switch
        {
            < 1 => throw new ArgumentOutOfRangeException(nameof(sira), sira, "Sıra 1'den küçük olamaz."),
            _ when sira <= ayar.DogrudanTur => TurDurumu.Son16,
            _ when sira <= ayar.PlayOffSon => TurDurumu.PlayOff,
            _ => TurDurumu.Elendi,
        };
    }

    private PuanSatiri SatirHesapla(Takim takim, IReadOnlyList<Mac> oynananlar)
    {
        // Her maçı bu takımın gözünden (attığı, yediği, aldığı puan) çevir
        var sonuclar = oynananlar
            .Where(m => m.Ev == takim.Ad || m.Deplasman == takim.Ad)
            .Select(m =>
            {
                var (evPuani, depPuani) = macServisi.PuanlariHesapla(m);
                return m.Ev == takim.Ad
                    ? (Atilan: m.EvGol!.Value, Yenilen: m.DepGol!.Value, Puan: evPuani)
                    : (Atilan: m.DepGol!.Value, Yenilen: m.EvGol!.Value, Puan: depPuani);
            })
            .ToList();

        return new PuanSatiri(
            takim,
            O: sonuclar.Count,
            G: sonuclar.Count(s => s.Atilan > s.Yenilen),
            B: sonuclar.Count(s => s.Atilan == s.Yenilen),
            M: sonuclar.Count(s => s.Atilan < s.Yenilen),
            AG: sonuclar.Sum(s => s.Atilan),
            YG: sonuclar.Sum(s => s.Yenilen),
            Puan: sonuclar.Sum(s => s.Puan));
    }
}
