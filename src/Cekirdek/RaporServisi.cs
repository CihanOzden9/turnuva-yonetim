namespace Cekirdek;

// Puan tablosundan türetilen raporlar (LINQ). Hepsi PuanDurumuServisi'nin
// sıralı tablosunu kaynak alır; sıralama kuralı burada tekrarlanmaz.
public sealed class RaporServisi(PuanDurumuServisi puanDurumu)
{
    // Ülkeye göre gruplama: takım sayısı ve takım başına ortalama puan.
    // Ortalaması yüksek ülke üstte; eşitse ülke adı sırasıyla.
    public async Task<IReadOnlyList<UlkeRaporu>> UlkeRaporuAsync(CancellationToken iptal = default)
    {
        var tablo = await puanDurumu.HesaplaAsync(iptal);

        return [.. tablo
            .GroupBy(s => s.Takim.Ulke)
            .Select(g => new UlkeRaporu(g.Key, g.Count(), g.Average(s => s.Puan)))
            .OrderByDescending(r => r.OrtalamaPuan)
            .ThenBy(r => r.Ulke, StringComparer.Ordinal)];
    }

    // Gol krallığı: en çok gol atan takımlar. Eşitlikte averaj, sonra takım adı.
    public async Task<IReadOnlyList<PuanSatiri>> EnCokGolAtanlarAsync(int adet = 5, CancellationToken iptal = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(adet);

        var tablo = await puanDurumu.HesaplaAsync(iptal);

        return [.. tablo
            .OrderByDescending(s => s.AG)
            .ThenByDescending(s => s.Averaj)
            .ThenBy(s => s.Takim.Ad, StringComparer.Ordinal)
            .Take(adet)];
    }

    // En az bir maç oynamış ve hiç kaybetmemiş takımlar (tablo sırasıyla).
    public async Task<IReadOnlyList<PuanSatiri>> YenilgisizTakimlarAsync(CancellationToken iptal = default)
    {
        var tablo = await puanDurumu.HesaplaAsync(iptal);

        return [.. tablo.Where(s => s.O > 0 && s.M == 0)];
    }

    // Belirli bir turdaki takımlar (ör. play-off'a kalanlar), tablo sırasıyla.
    public async Task<IReadOnlyList<PuanSatiri>> TurDurumunaGoreAsync(TurDurumu durum, CancellationToken iptal = default)
    {
        var tablo = await puanDurumu.HesaplaAsync(iptal);

        return [.. tablo.Where((_, sira) => puanDurumu.DurumBelirle(sira + 1) == durum)];
    }
}
