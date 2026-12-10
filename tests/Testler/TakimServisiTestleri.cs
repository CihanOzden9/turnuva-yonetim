using Cekirdek;
using Microsoft.Extensions.Logging.Abstractions;

namespace Testler;

public class TakimServisiTestleri
{
    private readonly BellekDepo<Takim> _depo = new();
    private readonly TakimServisi _servis;

    public TakimServisiTestleri()
        => _servis = new TakimServisi(_depo, NullLogger<TakimServisi>.Instance);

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
}
