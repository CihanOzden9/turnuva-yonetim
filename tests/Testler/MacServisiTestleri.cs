using Cekirdek;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Testler;

public class MacServisiTestleri
{
    // Rastgelelik yerine hep aynı skoru veren sahte üretici
    private sealed class SabitSkorUretici(int evGol, int depGol) : ISkorUretici
    {
        public (int EvGol, int DepGol) Uret(Takim ev, Takim deplasman) => (evGol, depGol);
    }

    private readonly BellekDepo<Mac> _maclar = new();
    private readonly BellekDepo<Takim> _takimlar = new();

    private MacServisi ServisKur(int uretilenEv = 2, int uretilenDep = 1, TurnuvaAyarlari? ayar = null)
        => new(_maclar, _takimlar, new SabitSkorUretici(uretilenEv, uretilenDep),
               Options.Create(ayar ?? new TurnuvaAyarlari()), NullLogger<MacServisi>.Instance);

    // A-B (1. hafta, id 1), C-D (1. hafta, id 2), A-C (2. hafta, id 3)
    private async Task OrnekVeriYukle()
    {
        await _takimlar.YazAsync([
            new Takim("A", "Türkiye", 60), new Takim("B", "İspanya", 70),
            new Takim("C", "İtalya", 50), new Takim("D", "Almanya", 40)]);
        await _maclar.YazAsync([
            new Mac(1, "A", "B", null, null, 1),
            new Mac(2, "C", "D", null, null, 1),
            new Mac(3, "A", "C", null, null, 2)]);
    }

    [Theory]
    [InlineData(2, 0, 3, 0)]
    [InlineData(1, 1, 1, 1)]
    [InlineData(0, 3, 0, 3)]
    public void Galibiyet_uc_beraberlik_bir_yenilgi_sifir_puan_verir(int evGol, int depGol, int evPuan, int depPuan)
    {
        var mac = new Mac(1, "A", "B", evGol, depGol, 1);

        var puanlar = ServisKur().PuanlariHesapla(mac);

        Assert.Equal((evPuan, depPuan), puanlar);
    }

    [Fact]
    public void Puan_ayari_degisince_puanlar_degisir()
    {
        var servis = ServisKur(ayar: new TurnuvaAyarlari { GalibiyetPuani = 2, BeraberlikPuani = 0 });

        Assert.Equal((2, 0), servis.PuanlariHesapla(new Mac(1, "A", "B", 1, 0, 1)));
        Assert.Equal((0, 0), servis.PuanlariHesapla(new Mac(2, "A", "B", 1, 1, 1)));
    }

    [Fact]
    public void Oynanmamis_macin_puani_hesaplanamaz()
    {
        var mac = new Mac(1, "A", "B", null, null, 1);

        Assert.Throws<InvalidOperationException>(() => ServisKur().PuanlariHesapla(mac));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    public async Task Negatif_gol_ArgumentOutOfRangeException_firlatir(int evGol, int depGol)
    {
        await OrnekVeriYukle();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => ServisKur().SonucGirAsync(1, evGol, depGol));
    }

    [Fact]
    public async Task Sonuc_girilince_mac_kaydedilir()
    {
        await OrnekVeriYukle();

        var sonuc = await ServisKur().SonucGirAsync(1, 3, 2);

        var beklenen = new Mac(1, "A", "B", 3, 2, 1);
        Assert.Equal(new Basarili<Mac>(beklenen), sonuc);
        Assert.Contains(beklenen, await _maclar.OkuAsync());
    }

    [Fact]
    public async Task Oynanmis_mac_tekrar_girilirse_Hatali_doner()
    {
        await OrnekVeriYukle();
        var servis = ServisKur();
        await servis.SonucGirAsync(1, 1, 0);

        var sonuc = await servis.SonucGirAsync(1, 5, 5);

        Assert.IsType<Hatali<Mac>>(sonuc);
        Assert.Contains(new Mac(1, "A", "B", 1, 0, 1), await _maclar.OkuAsync());
    }

    [Fact]
    public async Task Olmayan_mac_icin_Hatali_doner()
    {
        await OrnekVeriYukle();

        var sonuc = await ServisKur().SonucGirAsync(99, 1, 0);

        Assert.IsType<Hatali<Mac>>(sonuc);
    }

    [Fact]
    public async Task Mac_oynaninca_MacOynandi_olayi_tetiklenir()
    {
        await OrnekVeriYukle();
        var servis = ServisKur();
        var gelenler = new List<Mac>();
        servis.MacOynandi += (_, bilgi) => gelenler.Add(bilgi.Mac);

        await servis.SonucGirAsync(1, 2, 2);

        Assert.Equal([new Mac(1, "A", "B", 2, 2, 1)], gelenler);
    }

    [Fact]
    public async Task Hatali_girisde_MacOynandi_olayi_tetiklenmez()
    {
        await OrnekVeriYukle();
        var servis = ServisKur();
        int tetiklenme = 0;
        servis.MacOynandi += (_, _) => tetiklenme++;

        await servis.SonucGirAsync(99, 1, 0);

        Assert.Equal(0, tetiklenme);
    }

    [Fact]
    public async Task Simulasyon_uretilen_skoru_kaydeder()
    {
        await OrnekVeriYukle();

        var sonuc = await ServisKur(uretilenEv: 4, uretilenDep: 0).SimuleEtAsync(2);

        Assert.Equal(new Basarili<Mac>(new Mac(2, "C", "D", 4, 0, 1)), sonuc);
    }

    [Fact]
    public async Task Hafta_simule_edilince_yalniz_o_haftanin_maclari_oynanir()
    {
        await OrnekVeriYukle();
        var servis = ServisKur();
        int olaySayisi = 0;
        servis.MacOynandi += (_, _) => olaySayisi++;

        var sonuc = await servis.HaftayiSimuleEtAsync(1);

        var oynananlar = Assert.IsType<Basarili<IReadOnlyList<Mac>>>(sonuc).Deger;
        Assert.Equal([1, 2], oynananlar.Select(m => m.Id));
        Assert.Equal(2, olaySayisi);
        Assert.False((await _maclar.OkuAsync()).Single(m => m.Id == 3).Oynandi);
    }

    [Fact]
    public async Task Oynanacak_maci_olmayan_hafta_Hatali_doner()
    {
        await OrnekVeriYukle();
        var servis = ServisKur();
        await servis.HaftayiSimuleEtAsync(1);

        var sonuc = await servis.HaftayiSimuleEtAsync(1);

        Assert.IsType<Hatali<IReadOnlyList<Mac>>>(sonuc);
    }

    [Fact]
    public async Task Iptal_edilmis_token_OperationCanceledException_firlatir()
    {
        await OrnekVeriYukle();
        using var kaynak = new CancellationTokenSource();
        await kaynak.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => ServisKur().SonucGirAsync(1, 1, 0, kaynak.Token));
    }

    // ---- Hafta simülasyonu: üretici-tüketici (kanal) ----

    private sealed class YazmaHatasiVerenDepo(IDepo<Mac> ic) : IDepo<Mac>
    {
        public Task<IReadOnlyList<Mac>> OkuAsync(CancellationToken iptal = default) => ic.OkuAsync(iptal);

        public Task YazAsync(IReadOnlyList<Mac> ogeler, CancellationToken iptal = default)
            => throw new InvalidOperationException("Disk dolu.");
    }

    private sealed class HataVerenSkorUretici : ISkorUretici
    {
        public (int EvGol, int DepGol) Uret(Takim ev, Takim deplasman)
            => throw new InvalidOperationException("Skor üretilemedi.");
    }

    // Kanal kapasitesinden (8) çok maç: üretici bir ara beklemek zorunda kalır
    private async Task KalabalikHaftaYukle(int macSayisi = 20)
    {
        await _takimlar.YazAsync([.. Enumerable.Range(1, macSayisi).SelectMany(i =>
            new[] { new Takim($"E{i}", "X", 50), new Takim($"D{i}", "X", 50) })]);
        await _maclar.YazAsync([.. Enumerable.Range(1, macSayisi).Select(i => new Mac(i, $"E{i}", $"D{i}", null, null, 1))]);
    }

    [Fact]
    public async Task Kanal_kapasitesinden_cok_mac_olan_haftada_hepsi_oynanir_ve_her_biri_icin_olay_tetiklenir()
    {
        await KalabalikHaftaYukle(20);
        var servis = ServisKur();
        var olaylar = new List<int>();
        servis.MacOynandi += (_, bilgi) => olaylar.Add(bilgi.Mac.Id);

        var sonuc = await servis.HaftayiSimuleEtAsync(1);

        var oynananlar = Assert.IsType<Basarili<IReadOnlyList<Mac>>>(sonuc).Deger;
        Assert.Equal(Enumerable.Range(1, 20), oynananlar.Select(m => m.Id));
        Assert.Equal(Enumerable.Range(1, 20), olaylar.Order());
        Assert.All(await _maclar.OkuAsync(), m => Assert.True(m.Oynandi));
    }

    [Fact]
    public async Task Tuketici_hata_verirse_uretici_takilmaz_ve_hata_iletilir()
    {
        await KalabalikHaftaYukle(20);
        var servis = new MacServisi(new YazmaHatasiVerenDepo(_maclar), _takimlar, new SabitSkorUretici(1, 0),
            Options.Create(new TurnuvaAyarlari()), NullLogger<MacServisi>.Instance);

        var hata = await Assert.ThrowsAsync<InvalidOperationException>(() => servis.HaftayiSimuleEtAsync(1))
            .WaitAsync(TimeSpan.FromSeconds(5));   // takılırsa TimeoutException

        Assert.Equal("Disk dolu.", hata.Message);
    }

    [Fact]
    public async Task Uretici_hata_verirse_tuketici_takilmaz_ve_hata_iletilir()
    {
        await KalabalikHaftaYukle(20);
        var servis = new MacServisi(_maclar, _takimlar, new HataVerenSkorUretici(),
            Options.Create(new TurnuvaAyarlari()), NullLogger<MacServisi>.Instance);

        var hata = await Assert.ThrowsAsync<InvalidOperationException>(() => servis.HaftayiSimuleEtAsync(1))
            .WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal("Skor üretilemedi.", hata.Message);
    }

    [Fact]
    public async Task Iptal_edilmis_token_hafta_simulasyonunu_durdurur()
    {
        await KalabalikHaftaYukle(20);
        using var kaynak = new CancellationTokenSource();
        await kaynak.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => ServisKur().HaftayiSimuleEtAsync(1, kaynak.Token)).WaitAsync(TimeSpan.FromSeconds(5));
    }
}
