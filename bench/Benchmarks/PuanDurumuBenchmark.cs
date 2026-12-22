using BenchmarkDotNet.Attributes;
using Cekirdek;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Benchmarks;

// Puan tablosu hesabının süresi ve bellek ayırması, takım sayısı büyüdükçe.
// Her takım 8 maç oynamış, bütün maçlar bitmiş durumda.
[MemoryDiagnoser]
[SimpleJob(warmupCount: 3, iterationCount: 10)]
public class PuanDurumuBenchmark
{
    private PuanDurumuServisi _servis = null!;

    [Params(36, 360, 1000)]
    public int TakimSayisi { get; set; }

    [GlobalSetup]
    public void Hazirla()
    {
        const int macSayisi = 8;
        var rastgele = new Random(42);
        var ayarlar = Options.Create(new TurnuvaAyarlari());

        var takimlar = Enumerable.Range(0, TakimSayisi)
            .Select(i => new Takim($"Takım {i}", $"Ülke {i % 20}", 50))
            .ToList();

        // Halka düzeni: her takım kendinden sonraki 4 takıma ev sahibi olur
        var maclar = new List<Mac>();
        for (int uzaklik = 1; uzaklik <= macSayisi / 2; uzaklik++)
        {
            for (int i = 0; i < TakimSayisi; i++)
            {
                maclar.Add(new Mac(maclar.Count + 1, takimlar[i].Ad,
                    takimlar[(i + uzaklik) % TakimSayisi].Ad,
                    rastgele.Next(0, 5), rastgele.Next(0, 5), uzaklik));
            }
        }

        var takimDeposu = new SabitDepo<Takim>(takimlar);
        var macDeposu = new SabitDepo<Mac>(maclar);
        var macServisi = new MacServisi(macDeposu, takimDeposu, new GucTabanliSkorUretici(rastgele),
                                        ayarlar, NullLogger<MacServisi>.Instance);
        _servis = new PuanDurumuServisi(takimDeposu, macDeposu, macServisi, ayarlar);
    }

    [Benchmark]
    public Task<IReadOnlyList<PuanSatiri>> PuanTablosu() => _servis.HesaplaAsync();
}
