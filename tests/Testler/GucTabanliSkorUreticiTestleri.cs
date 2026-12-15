using Cekirdek;

namespace Testler;

public class GucTabanliSkorUreticiTestleri
{
    [Fact]
    public void Uretilen_goller_negatif_olmaz_ve_ayni_tohumla_ayni_cikar()
    {
        var ev = new Takim("A", "Türkiye", 90);
        var dep = new Takim("B", "İspanya", 30);
        var birinci = new GucTabanliSkorUretici(new Random(42));
        var ikinci = new GucTabanliSkorUretici(new Random(42));

        for (int i = 0; i < 200; i++)
        {
            var skor = birinci.Uret(ev, dep);

            Assert.True(skor.EvGol >= 0 && skor.DepGol >= 0);
            Assert.Equal(skor, ikinci.Uret(ev, dep));
        }
    }

    [Fact]
    public void Guclu_takim_uzun_vadede_daha_cok_gol_atar()
    {
        var guclu = new Takim("A", "Türkiye", 95);
        var zayif = new Takim("B", "İspanya", 10);
        var uretici = new GucTabanliSkorUretici(new Random(7));

        var skorlar = Enumerable.Range(0, 2000).Select(_ => uretici.Uret(guclu, zayif)).ToList();

        Assert.True(skorlar.Average(s => s.EvGol) > skorlar.Average(s => s.DepGol));
    }

    [Fact]
    public void Null_takim_ArgumentNullException_firlatir()
    {
        var uretici = new GucTabanliSkorUretici(new Random(1));

        Assert.Throws<ArgumentNullException>(() => uretici.Uret(null!, new Takim("B", "X", 50)));
    }
}
