using Cekirdek;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Testler;

public class FiksturServisiTestleri
{
    private readonly BellekDepo<Takim> _takimlar = new();
    private readonly BellekDepo<Mac> _maclar = new();

    private FiksturServisi ServisKur(int takimSayisi = 36, int macSayisi = 8)
        => new(_takimlar, _maclar,
               Options.Create(new TurnuvaAyarlari { TakimSayisi = takimSayisi, MacSayisi = macSayisi }),
               NullLogger<FiksturServisi>.Instance);

    private Task TakimlariDoldur(int adet)
        => _takimlar.YazAsync([.. Enumerable.Range(1, adet).Select(i => new Takim($"Takım {i}", "Ülke", 50))]);

    private static IReadOnlyList<Mac> Maclar(Sonuc<IReadOnlyList<Mac>> sonuc)
        => Assert.IsType<Basarili<IReadOnlyList<Mac>>>(sonuc).Deger;

    [Fact]
    public async Task Her_takim_tam_sekiz_mac_oynar()
    {
        await TakimlariDoldur(36);

        var maclar = Maclar(await ServisKur().OlusturAsync());

        Assert.Equal(144, maclar.Count);
        var macSayilari = maclar.SelectMany(m => new[] { m.Ev, m.Deplasman })
                                .GroupBy(ad => ad)
                                .ToList();
        Assert.Equal(36, macSayilari.Count);
        Assert.All(macSayilari, g => Assert.Equal(8, g.Count()));
    }

    [Fact]
    public async Task Her_takim_dort_evinde_dort_deplasmanda_oynar()
    {
        await TakimlariDoldur(36);

        var maclar = Maclar(await ServisKur().OlusturAsync());

        Assert.All(maclar.GroupBy(m => m.Ev), g => Assert.Equal(4, g.Count()));
        Assert.All(maclar.GroupBy(m => m.Deplasman), g => Assert.Equal(4, g.Count()));
    }

    [Fact]
    public async Task Takim_kendisiyle_eslesmez()
    {
        await TakimlariDoldur(36);

        var maclar = Maclar(await ServisKur().OlusturAsync());

        Assert.All(maclar, m => Assert.NotEqual(m.Ev, m.Deplasman));
    }

    [Fact]
    public async Task Ayni_eslesme_iki_kez_yok()
    {
        await TakimlariDoldur(36);

        var maclar = Maclar(await ServisKur().OlusturAsync());

        var ciftler = maclar.Select(m => string.CompareOrdinal(m.Ev, m.Deplasman) < 0
            ? (m.Ev, m.Deplasman)
            : (m.Deplasman, m.Ev));
        Assert.Equal(maclar.Count, ciftler.Distinct().Count());
    }

    [Fact]
    public async Task Fikstur_tam_sekiz_hafta_surer()
    {
        await TakimlariDoldur(36);

        var maclar = Maclar(await ServisKur().OlusturAsync());

        Assert.Equal(Enumerable.Range(1, 8), maclar.Select(m => m.Hafta).Distinct().Order());
        Assert.All(maclar.GroupBy(m => m.Hafta), g => Assert.Equal(18, g.Count()));
    }

    [Fact]
    public async Task Her_takim_her_hafta_tam_bir_mac_oynar()
    {
        await TakimlariDoldur(36);

        var maclar = Maclar(await ServisKur().OlusturAsync());

        foreach (var hafta in maclar.GroupBy(m => m.Hafta))
        {
            var oynayanlar = hafta.SelectMany(m => new[] { m.Ev, m.Deplasman }).ToList();
            Assert.Equal(36, oynayanlar.Distinct().Count());
            Assert.Equal(36, oynayanlar.Count);
        }
    }

    [Fact]
    public async Task Maclar_hafta_sirasiyla_numaralanir()
    {
        await TakimlariDoldur(36);

        var maclar = Maclar(await ServisKur().OlusturAsync());

        Assert.Equal(Enumerable.Range(1, 144), maclar.Select(m => m.Id));
        Assert.Equal(maclar.Select(m => m.Hafta).Order(), maclar.Select(m => m.Hafta));
    }

    [Fact]
    public async Task Takim_sayisi_tekse_Hatali_doner()
    {
        await TakimlariDoldur(7);

        var sonuc = await ServisKur(takimSayisi: 7, macSayisi: 4).OlusturAsync();

        Assert.IsType<Hatali<IReadOnlyList<Mac>>>(sonuc);
    }

    [Fact]
    public async Task Olusan_maclar_depoya_yazilir_ve_oynanmamistir()
    {
        await TakimlariDoldur(8);

        var sonuc = await ServisKur(takimSayisi: 8, macSayisi: 4).OlusturAsync();

        var kayitli = await _maclar.OkuAsync();
        Assert.Equal(Maclar(sonuc), kayitli);
        Assert.All(kayitli, m => Assert.False(m.Oynandi));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(35)]
    [InlineData(37)]
    public async Task Takim_sayisi_ayarla_uyusmuyorsa_Hatali_doner(int mevcutTakim)
    {
        await TakimlariDoldur(mevcutTakim);

        var sonuc = await ServisKur(takimSayisi: 36).OlusturAsync();

        Assert.IsType<Hatali<IReadOnlyList<Mac>>>(sonuc);
        Assert.Empty(await _maclar.OkuAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public async Task Mac_sayisi_gecersizse_Hatali_doner(int macSayisi)
    {
        await TakimlariDoldur(36);

        var sonuc = await ServisKur(macSayisi: macSayisi).OlusturAsync();

        Assert.IsType<Hatali<IReadOnlyList<Mac>>>(sonuc);
    }

    [Fact]
    public async Task Fikstur_zaten_varsa_InvalidOperationException_firlatir()
    {
        await TakimlariDoldur(8);
        var servis = ServisKur(takimSayisi: 8, macSayisi: 4);
        await servis.OlusturAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => servis.OlusturAsync());
    }

    [Fact]
    public async Task Iptal_edilmis_token_OperationCanceledException_firlatir()
    {
        await TakimlariDoldur(36);
        using var kaynak = new CancellationTokenSource();
        await kaynak.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => ServisKur().OlusturAsync(kaynak.Token));
    }
}
