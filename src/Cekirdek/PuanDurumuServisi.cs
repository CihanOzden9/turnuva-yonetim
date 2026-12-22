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
    // Bir takımın o ana kadarki toplamları. Sınıf (referans) olduğu için sözlükten
    // alınıp doğrudan güncellenir.
    private sealed class Toplam
    {
        public int Oynanan, Galibiyet, Beraberlik, Maglubiyet, Atilan, Yenilen, Puan;

        public void Ekle(int atilan, int yenilen, int puan)
        {
            Oynanan++;
            Atilan += atilan;
            Yenilen += yenilen;
            Puan += puan;

            if (atilan > yenilen)
                Galibiyet++;
            else if (atilan == yenilen)
                Beraberlik++;
            else
                Maglubiyet++;
        }
    }

    public async Task<IReadOnlyList<PuanSatiri>> HesaplaAsync(CancellationToken iptal = default)
    {
        var takimOkuma = takimDeposu.OkuAsync(iptal);
        var macOkuma = macDeposu.OkuAsync(iptal);
        await Task.WhenAll(takimOkuma, macOkuma);
        var takimlar = await takimOkuma;
        var maclar = await macOkuma;

        // Tek geçiş (takım + maç): her oynanmış maç iki takımın toplamına bir kez eklenir.
        // Eskiden her takım için bütün maçlar taranıyordu (takım x maç).
        var toplamlar = new Dictionary<string, Toplam>(takimlar.Count, StringComparer.Ordinal);
        foreach (var takim in takimlar)
            toplamlar.TryAdd(takim.Ad, new Toplam());

        foreach (var mac in maclar)
        {
            if (!mac.Oynandi)
                continue;

            var (evPuani, depPuani) = macServisi.PuanlariHesapla(mac);
            int evGol = mac.EvGol!.Value;
            int depGol = mac.DepGol!.Value;

            if (toplamlar.TryGetValue(mac.Ev, out var ev))
                ev.Ekle(evGol, depGol, evPuani);
            if (toplamlar.TryGetValue(mac.Deplasman, out var dep))
                dep.Ekle(depGol, evGol, depPuani);
        }

        return [.. takimlar
            .Select(t => SatirOlustur(t, toplamlar[t.Ad]))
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

    private static PuanSatiri SatirOlustur(Takim takim, Toplam t)
        => new(takim, t.Oynanan, t.Galibiyet, t.Beraberlik, t.Maglubiyet, t.Atilan, t.Yenilen, t.Puan);
}
