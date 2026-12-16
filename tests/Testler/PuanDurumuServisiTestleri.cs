using Cekirdek;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Testler;

public class PuanDurumuServisiTestleri
{
    private readonly BellekDepo<Takim> _takimlar = new();
    private readonly BellekDepo<Mac> _maclar = new();

    private PuanDurumuServisi ServisKur(TurnuvaAyarlari? ayar = null)
    {
        var ayarlar = Options.Create(ayar ?? new TurnuvaAyarlari());
        var macServisi = new MacServisi(_maclar, _takimlar, new GucTabanliSkorUretici(new Random(1)),
                                        ayarlar, NullLogger<MacServisi>.Instance);
        return new PuanDurumuServisi(_takimlar, _maclar, macServisi, ayarlar);
    }

    private Task TakimlariYukle(params string[] adlar)
        => _takimlar.YazAsync([.. adlar.Select(ad => new Takim(ad, "Ülke", 50))]);

    private Task MaclariYukle(params Mac[] maclar) => _maclar.YazAsync(maclar);

    private static Mac Oynanan(int id, string ev, string dep, int evGol, int depGol)
        => new(id, ev, dep, evGol, depGol, id);

    [Fact]
    public async Task Takim_yokken_tablo_bos_doner()
    {
        var tablo = await ServisKur().HesaplaAsync();

        Assert.Empty(tablo);
    }

    [Fact]
    public async Task Satir_oynanan_maclardan_hesaplanir()
    {
        await TakimlariYukle("A", "B", "C", "D");
        await MaclariYukle(
            Oynanan(1, "A", "B", 3, 1),   // A galip (evinde)
            Oynanan(2, "C", "A", 2, 2),   // A berabere (deplasmanda)
            Oynanan(3, "D", "A", 1, 0));  // A mağlup

        var a = (await ServisKur().HesaplaAsync()).Single(s => s.Takim.Ad == "A");

        Assert.Equal(new PuanSatiri(a.Takim, O: 3, G: 1, B: 1, M: 1, AG: 5, YG: 4, Puan: 4), a);
        Assert.Equal(1, a.Averaj);
    }

    [Fact]
    public async Task Oynanmamis_mac_tabloya_sayilmaz()
    {
        await TakimlariYukle("A", "B");
        await MaclariYukle(new Mac(1, "A", "B", null, null, 1));

        var tablo = await ServisKur().HesaplaAsync();

        Assert.All(tablo, s => Assert.Equal((0, 0), (s.O, s.Puan)));
    }

    [Fact]
    public async Task Puani_yuksek_olan_ustte_siralanir()
    {
        await TakimlariYukle("A", "B");
        await MaclariYukle(Oynanan(1, "A", "B", 0, 1));

        var tablo = await ServisKur().HesaplaAsync();

        Assert.Equal(["B", "A"], tablo.Select(s => s.Takim.Ad));
    }

    [Fact]
    public async Task Esit_puanda_averaji_yuksek_olan_ustte()
    {
        await TakimlariYukle("A", "B", "C", "D");
        await MaclariYukle(
            Oynanan(1, "A", "C", 1, 0),
            Oynanan(2, "B", "D", 3, 0));

        var tablo = await ServisKur().HesaplaAsync();

        Assert.Equal(["B", "A"], tablo.Take(2).Select(s => s.Takim.Ad));
    }

    [Fact]
    public async Task Esit_averajda_cok_gol_atan_ustte()
    {
        await TakimlariYukle("A", "B", "C", "D");
        await MaclariYukle(
            Oynanan(1, "A", "C", 1, 0),
            Oynanan(2, "B", "D", 4, 3));

        var tablo = await ServisKur().HesaplaAsync();

        Assert.Equal(["B", "A"], tablo.Take(2).Select(s => s.Takim.Ad));
    }

    [Fact]
    public async Task Galibiyet_puani_degisince_tablo_degisir()
    {
        await TakimlariYukle("A", "B");
        await MaclariYukle(Oynanan(1, "A", "B", 1, 0));

        var tablo = await ServisKur(new TurnuvaAyarlari { GalibiyetPuani = 2 }).HesaplaAsync();

        Assert.Equal(2, tablo[0].Puan);
    }

    [Theory]
    [InlineData(1, TurDurumu.Son16)]
    [InlineData(8, TurDurumu.Son16)]
    [InlineData(9, TurDurumu.PlayOff)]
    [InlineData(24, TurDurumu.PlayOff)]
    [InlineData(25, TurDurumu.Elendi)]
    [InlineData(36, TurDurumu.Elendi)]
    public void Siraya_gore_durum_belirlenir(int sira, TurDurumu beklenen)
    {
        Assert.Equal(beklenen, ServisKur().DurumBelirle(sira));
    }

    [Fact]
    public void Sifirinci_sira_ArgumentOutOfRangeException_firlatir()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ServisKur().DurumBelirle(0));
    }

    [Fact]
    public async Task Iptal_edilmis_token_OperationCanceledException_firlatir()
    {
        using var kaynak = new CancellationTokenSource();
        await kaynak.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => ServisKur().HesaplaAsync(kaynak.Token));
    }
}
