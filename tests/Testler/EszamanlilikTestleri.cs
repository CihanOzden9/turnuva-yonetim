using Cekirdek;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Testler;

// 12. hafta: yarış durumu. Servisler "oku, değiştir, yaz" yapar; iki çağrı aynı anda
// girerse ikisi de eski listeyi okuyup biri diğerinin yazdığını ezebilir (kayıp güncelleme).
// Kilit (SemaphoreSlim) bunu önler.
public class EszamanlilikTestleri
{
    // Okuma ile yazma arasına boşluk koyar; yarışı her çalıştırmada görünür kılar.
    private sealed class YavasDepo<T>(IDepo<T> ic) : IDepo<T>
    {
        public async Task<IReadOnlyList<T>> OkuAsync(CancellationToken iptal = default)
        {
            var okunan = await ic.OkuAsync(iptal);
            await Task.Delay(10, iptal);
            return okunan;
        }

        public Task YazAsync(IReadOnlyList<T> ogeler, CancellationToken iptal = default)
            => ic.YazAsync(ogeler, iptal);
    }

    private readonly BellekDepo<Takim> _takimIci = new();
    private readonly BellekDepo<Mac> _macIci = new();

    [Fact]
    public async Task Ayni_anda_eklenen_farkli_takimlarin_hepsi_kaydedilir()
    {
        var servis = new TakimServisi(new YavasDepo<Takim>(_takimIci), NullLogger<TakimServisi>.Instance);

        var sonuclar = await Task.WhenAll(Enumerable.Range(1, 30)
            .Select(i => servis.EkleAsync(new Takim($"Takım {i}", "Ülke", 50))));

        Assert.All(sonuclar, s => Assert.IsType<Basarili<Takim>>(s));
        Assert.Equal(30, (await _takimIci.OkuAsync()).Count);
    }

    [Fact]
    public async Task Ayni_anda_ayni_adli_takim_eklenince_yalniz_biri_basarili_olur()
    {
        var servis = new TakimServisi(new YavasDepo<Takim>(_takimIci), NullLogger<TakimServisi>.Instance);

        var sonuclar = await Task.WhenAll(Enumerable.Range(1, 10)
            .Select(_ => servis.EkleAsync(new Takim("Real Madrid", "İspanya", 90))));

        Assert.Equal(1, sonuclar.Count(s => s is Basarili<Takim>));
        Assert.Single(await _takimIci.OkuAsync());
    }

    [Fact]
    public async Task Ayni_anda_girilen_mac_sonuclarinin_hepsi_kaydedilir()
    {
        await _macIci.YazAsync([.. Enumerable.Range(1, 10).Select(i => new Mac(i, $"E{i}", $"D{i}", null, null, 1))]);
        var servis = MacServisiKur();

        var sonuclar = await Task.WhenAll(Enumerable.Range(1, 10).Select(i => servis.SonucGirAsync(i, 1, 0)));

        Assert.All(sonuclar, s => Assert.IsType<Basarili<Mac>>(s));
        Assert.All(await _macIci.OkuAsync(), m => Assert.True(m.Oynandi));
    }

    [Fact]
    public async Task Ayni_anda_iki_fikstur_olusturulursa_yalniz_biri_olusur()
    {
        await _takimIci.YazAsync([.. Enumerable.Range(1, 8).Select(i => new Takim($"Takım {i}", "Ülke", 50))]);
        var servis = new FiksturServisi(_takimIci, new YavasDepo<Mac>(_macIci),
            Options.Create(new TurnuvaAyarlari { TakimSayisi = 8, MacSayisi = 4 }),
            NullLogger<FiksturServisi>.Instance);

        async Task<object> Dene()
        {
            try { return await servis.OlusturAsync(); }
            catch (InvalidOperationException hata) { return hata; }
        }
        var sonuclar = await Task.WhenAll(Dene(), Dene());

        Assert.Equal(1, sonuclar.Count(s => s is Basarili<IReadOnlyList<Mac>>));
        Assert.Equal(1, sonuclar.Count(s => s is InvalidOperationException));
        Assert.Equal(16, (await _macIci.OkuAsync()).Count);
    }

    private MacServisi MacServisiKur()
        => new(new YavasDepo<Mac>(_macIci), _takimIci, new GucTabanliSkorUretici(new Random(1)),
               Options.Create(new TurnuvaAyarlari()), NullLogger<MacServisi>.Instance);
}
