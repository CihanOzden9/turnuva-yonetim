using Cekirdek;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Testler;

public class RaporServisiTestleri
{
    private readonly BellekDepo<Takim> _takimlar = new();
    private readonly BellekDepo<Mac> _maclar = new();

    private RaporServisi ServisKur(TurnuvaAyarlari? ayar = null)
    {
        var ayarlar = Options.Create(ayar ?? new TurnuvaAyarlari());
        var macServisi = new MacServisi(_maclar, _takimlar, new GucTabanliSkorUretici(new Random(1)),
                                        ayarlar, NullLogger<MacServisi>.Instance);
        var puanDurumu = new PuanDurumuServisi(_takimlar, _maclar, macServisi, ayarlar);
        return new RaporServisi(puanDurumu);
    }

    private Task TakimlariYukle(params (string Ad, string Ulke)[] takimlar)
        => _takimlar.YazAsync([.. takimlar.Select(t => new Takim(t.Ad, t.Ulke, 50))]);

    private Task MaclariYukle(params Mac[] maclar) => _maclar.YazAsync(maclar);

    private static Mac Oynanan(int id, string ev, string dep, int evGol, int depGol)
        => new(id, ev, dep, evGol, depGol, id);

    // A(TR) B(TR) C(ES) D(ES) E(FR); A:3p B:0p C:3p D:0p E:0p -> A,C önde
    private async Task OrnekLigYukle()
    {
        await TakimlariYukle(("A", "TR"), ("B", "TR"), ("C", "ES"), ("D", "ES"), ("E", "FR"));
        await MaclariYukle(
            Oynanan(1, "A", "B", 4, 0),
            Oynanan(2, "C", "D", 1, 0));
    }

    [Fact]
    public async Task Takim_yokken_raporlar_bos_doner()
    {
        var servis = ServisKur();

        Assert.Empty(await servis.UlkeRaporuAsync());
        Assert.Empty(await servis.EnCokGolAtanlarAsync());
        Assert.Empty(await servis.YenilgisizTakimlarAsync());
        Assert.Empty(await servis.TurDurumunaGoreAsync(TurDurumu.Son16));
    }

    [Fact]
    public async Task Ulke_raporu_takim_sayisi_ve_ortalama_puani_verir()
    {
        await OrnekLigYukle();

        var rapor = await ServisKur().UlkeRaporuAsync();

        // TR: (3+0)/2 = 1,5 · ES: (3+0)/2 = 1,5 · FR: 0 -> eşitlikte ülke adı sırası
        Assert.Equal(
            [new UlkeRaporu("ES", 2, 1.5), new UlkeRaporu("TR", 2, 1.5), new UlkeRaporu("FR", 1, 0)],
            rapor);
    }

    [Fact]
    public async Task Ulke_raporunda_ortalamasi_yuksek_ulke_ustte_olur()
    {
        await TakimlariYukle(("A", "TR"), ("B", "ES"), ("C", "ES"));
        await MaclariYukle(
            Oynanan(1, "B", "A", 1, 0),
            Oynanan(2, "C", "A", 2, 1));

        var rapor = await ServisKur().UlkeRaporuAsync();

        Assert.Equal(["ES", "TR"], rapor.Select(r => r.Ulke));
        Assert.Equal(3.0, rapor[0].OrtalamaPuan);
    }

    [Fact]
    public async Task Gol_krallari_en_cok_gol_atandan_baslar_ve_adetle_sinirlanir()
    {
        await OrnekLigYukle();

        var liste = await ServisKur().EnCokGolAtanlarAsync(2);

        Assert.Equal(["A", "C"], liste.Select(s => s.Takim.Ad));
        Assert.Equal([4, 1], liste.Select(s => s.AG));
    }

    [Fact]
    public async Task Gol_krallarinda_esitlik_averajla_bozulur()
    {
        await TakimlariYukle(("A", "TR"), ("B", "TR"), ("C", "ES"), ("D", "ES"));
        await MaclariYukle(
            Oynanan(1, "A", "C", 2, 0),   // A: 2 gol, averaj +2
            Oynanan(2, "B", "D", 2, 3));  // B: 2 gol, averaj -1

        var liste = await ServisKur().EnCokGolAtanlarAsync(2);

        Assert.Equal(["D", "A"], liste.Select(s => s.Takim.Ad));   // D 3 gol; A ve B'den averajı iyi olan A
    }

    [Fact]
    public async Task Gol_krallarinda_adet_takim_sayisindan_fazlaysa_hepsi_doner()
    {
        await OrnekLigYukle();

        var liste = await ServisKur().EnCokGolAtanlarAsync(50);

        Assert.Equal(5, liste.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task Gol_krallarinda_adet_pozitif_olmalidir(int adet)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => ServisKur().EnCokGolAtanlarAsync(adet));
    }

    [Fact]
    public async Task Yenilgisizler_beraberlik_yapanlari_icerir_maci_olmayanlari_icermez()
    {
        await TakimlariYukle(("A", "TR"), ("B", "TR"), ("C", "ES"), ("D", "ES"), ("E", "FR"));
        await MaclariYukle(
            Oynanan(1, "A", "B", 1, 1),   // ikisi de yenilgisiz
            Oynanan(2, "C", "D", 2, 0));  // C yenilgisiz, D yenilmiş; E hiç oynamadı

        var liste = await ServisKur().YenilgisizTakimlarAsync();

        Assert.Equal(["C", "A", "B"], liste.Select(s => s.Takim.Ad));
    }

    [Fact]
    public async Task Tur_durumuna_gore_siralamadaki_takimlar_secilir()
    {
        // 1. sıra doğrudan tur, 2.-3. sıra play-off, kalanı elenir
        await OrnekLigYukle();
        var servis = ServisKur(new TurnuvaAyarlari { DogrudanTur = 1, PlayOffSon = 3 });

        var son16 = await servis.TurDurumunaGoreAsync(TurDurumu.Son16);
        var playOff = await servis.TurDurumunaGoreAsync(TurDurumu.PlayOff);
        var elenen = await servis.TurDurumunaGoreAsync(TurDurumu.Elendi);

        Assert.Equal(["A"], son16.Select(s => s.Takim.Ad));
        // Tablo: A (3p), C (3p, averaj +1), E (0p, averaj 0), D (0p, -1), B (0p, -4)
        Assert.Equal(["C", "E"], playOff.Select(s => s.Takim.Ad));
        Assert.Equal(["D", "B"], elenen.Select(s => s.Takim.Ad));
    }

    [Fact]
    public async Task Iptal_edilmis_token_OperationCanceledException_firlatir()
    {
        using var kaynak = new CancellationTokenSource();
        await kaynak.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => ServisKur().UlkeRaporuAsync(kaynak.Token));
    }
}
