using Altyapi;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Testler;

// Dosyaya yazarken program kapanır, iptal edilir ya da iki yazma çakışırsa dosya bozulmamalı.
// JsonDepo bu yüzden önce geçici dosyaya yazar, bitince asıl dosyanın üstüne taşır.
public sealed class JsonDepoGuvenliYazmaTestleri : IDisposable
{
    private readonly string _klasor =
        Path.Combine(Path.GetTempPath(), "sd329-yazma-" + Guid.NewGuid().ToString("N"));

    private readonly List<JsonDepo<Kayit>> _depolar = [];

    private JsonDepo<Kayit> DepoKur()
    {
        var depo = new JsonDepo<Kayit>(Options.Create(new DepoAyarlari { Klasor = _klasor }),
                                       NullLogger<JsonDepo<Kayit>>.Instance);
        _depolar.Add(depo);
        return depo;
    }

    [Fact]
    public async Task Yazma_bitince_gecici_dosya_kalmaz()
    {
        var depo = DepoKur();

        await depo.YazAsync([new Kayit("A", 1)]);

        Assert.Equal(["Kayit.json"], Directory.GetFiles(_klasor).Select(Path.GetFileName));
    }

    [Fact]
    public async Task Iptal_edilen_yazma_eski_dosyayi_bozmaz_ve_gecici_dosya_birakmaz()
    {
        var depo = DepoKur();
        Kayit[] eski = [new("Eski", 1), new("Kayıt", 2)];
        await depo.YazAsync(eski);
        using var kaynak = new CancellationTokenSource();
        await kaynak.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => depo.YazAsync([new Kayit("Yeni", 3)], kaynak.Token));

        Assert.Equal(eski, await depo.OkuAsync());
        Assert.Equal(["Kayit.json"], Directory.GetFiles(_klasor).Select(Path.GetFileName));
    }

    [Fact]
    public async Task Ayni_anda_yapilan_yazmalar_dosyayi_bozmaz()
    {
        var depo = DepoKur();
        var listeler = Enumerable.Range(1, 20)
            .Select(i => (IReadOnlyList<Kayit>)[.. Enumerable.Range(1, i).Select(n => new Kayit($"K{n}", n))])
            .ToList();

        await Task.WhenAll(listeler.Select(l => depo.YazAsync(l)));

        var okunan = await depo.OkuAsync();   // bozuksa JSON hatası verir
        Assert.Contains(listeler, l => l.SequenceEqual(okunan));
        Assert.Equal(["Kayit.json"], Directory.GetFiles(_klasor).Select(Path.GetFileName));
    }

    public void Dispose()
    {
        foreach (var depo in _depolar)
            depo.Dispose();
        if (Directory.Exists(_klasor))
            Directory.Delete(_klasor, recursive: true);
    }

    public sealed record Kayit(string Ad, int Sayi);
}
