using Cekirdek;
using Microsoft.Extensions.Logging.Abstractions;

namespace Testler;

public sealed class TakimServisiTestleri : IDisposable
{
    private readonly BellekDepo<Takim> _depo = new();
    private readonly TakimServisi _servis;

    public TakimServisiTestleri()
        => _servis = new TakimServisi(_depo, NullLogger<TakimServisi>.Instance);

    public void Dispose() => _servis.Dispose();

    [Fact]
    public async Task Gecerli_takim_eklenince_Basarili_doner()
    {
        var takim = new Takim("Galatasaray", "Türkiye", 80);

        var sonuc = await _servis.EkleAsync(takim);

        Assert.Equal(new Basarili<Takim>(takim), sonuc);
        Assert.Equal([takim], await _depo.OkuAsync());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Bos_adli_takim_Hatali_doner(string ad)
    {
        var sonuc = await _servis.EkleAsync(new Takim(ad, "Türkiye", 50));

        Assert.IsType<Hatali<Takim>>(sonuc);
        Assert.Empty(await _depo.OkuAsync());
    }

    [Fact]
    public async Task Ayni_adli_ikinci_takim_Hatali_doner()
    {
        await _servis.EkleAsync(new Takim("Real Madrid", "İspanya", 95));

        var sonuc = await _servis.EkleAsync(new Takim("real madrid", "İspanya", 90));

        Assert.IsType<Hatali<Takim>>(sonuc);
        Assert.Single(await _depo.OkuAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task Guc_sinir_disindaysa_Hatali_doner(int guc)
    {
        var sonuc = await _servis.EkleAsync(new Takim("Inter", "İtalya", guc));

        Assert.IsType<Hatali<Takim>>(sonuc);
        Assert.Empty(await _depo.OkuAsync());
    }

    [Fact]
    public async Task Null_takim_ArgumentNullException_firlatir()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _servis.EkleAsync(null!));
    }

    private static Takim[] UcTakim() =>
        [new("A", "TR", 50), new("B", "ES", 60), new("C", "IT", 70)];

    [Fact]
    public async Task Toplu_ekleme_gecerli_listeyi_tek_seferde_ekler()
    {
        var sonuc = await _servis.TopluEkleAsync(UcTakim());

        Assert.Equal(new Basarili<int>(3), sonuc);
        Assert.Equal(3, (await _depo.OkuAsync()).Count);
    }

    [Fact]
    public async Task Toplu_ekleme_mevcut_takimlari_korur()
    {
        await _servis.EkleAsync(new Takim("Z", "TR", 40));

        await _servis.TopluEkleAsync(UcTakim());

        Assert.Equal(4, (await _depo.OkuAsync()).Count);
    }

    [Fact]
    public async Task Toplu_ekleme_listede_ayni_ad_varsa_Hatali_doner_ve_hicbiri_eklenmez()
    {
        var sonuc = await _servis.TopluEkleAsync([new Takim("A", "TR", 50), new Takim("a", "ES", 60)]);

        Assert.IsType<Hatali<int>>(sonuc);
        Assert.Empty(await _depo.OkuAsync());
    }

    [Fact]
    public async Task Toplu_ekleme_mevcut_takimla_cakisirsa_Hatali_doner_ve_hicbiri_eklenmez()
    {
        await _servis.EkleAsync(new Takim("B", "TR", 40));

        var sonuc = await _servis.TopluEkleAsync(UcTakim());

        Assert.IsType<Hatali<int>>(sonuc);
        Assert.Single(await _depo.OkuAsync());
    }

    [Fact]
    public async Task Toplu_ekleme_gecersiz_takim_varsa_Hatali_doner_ve_hicbiri_eklenmez()
    {
        var sonuc = await _servis.TopluEkleAsync([new Takim("A", "TR", 50), new Takim("B", "ES", 101)]);

        Assert.IsType<Hatali<int>>(sonuc);
        Assert.Empty(await _depo.OkuAsync());
    }

    [Fact]
    public async Task Toplu_ekleme_bos_liste_Hatali_doner()
    {
        var sonuc = await _servis.TopluEkleAsync([]);

        Assert.IsType<Hatali<int>>(sonuc);
    }

    [Fact]
    public async Task Toplu_ekleme_null_liste_ArgumentNullException_firlatir()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _servis.TopluEkleAsync(null!));
    }
}
