using Cekirdek;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Testler;

public class OrnekVeriTestleri
{
    [Fact]
    public void Ornek_veride_36_takim_var_adlari_benzersiz()
    {
        Assert.Equal(36, OrnekVeri.Takimlar.Count);
        Assert.Equal(36, OrnekVeri.Takimlar.Select(t => t.Ad).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void Ornek_takimlarin_gucleri_gecerli_aralikta()
    {
        Assert.All(OrnekVeri.Takimlar, t =>
            Assert.InRange(t.Guc, TakimServisi.EnDusukGuc, TakimServisi.EnYuksekGuc));
    }

    [Fact]
    public async Task Ornek_takimlar_yuklenir_ve_uzerlerinde_fikstur_kurulur()
    {
        var takimlar = new BellekDepo<Takim>();
        var maclar = new BellekDepo<Mac>();
        using var takimServisi = new TakimServisi(takimlar, NullLogger<TakimServisi>.Instance);
        using var fiksturServisi = new FiksturServisi(takimlar, maclar,
            Options.Create(new TurnuvaAyarlari()), NullLogger<FiksturServisi>.Instance);

        var yukleme = await takimServisi.TopluEkleAsync(OrnekVeri.Takimlar);
        var fikstur = await fiksturServisi.OlusturAsync();

        Assert.Equal(new Basarili<int>(36), yukleme);
        Assert.Equal(144, Assert.IsType<Basarili<IReadOnlyList<Mac>>>(fikstur).Deger.Count);
    }
}
