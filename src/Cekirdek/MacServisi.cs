using System.Runtime.ExceptionServices;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cekirdek;

// Maç sonucu girme, simülasyon ve puanlama kuralları.
//
// Eşzamanlılık (12. hafta): sonuç girmek "bütün maçları oku, birini değiştir, hepsini yaz"
// demektir; iki sonuç aynı anda girilirse biri kaybolurdu. Kilit bunu sıraya sokar.
// Olay, kilit bırakıldıktan sonra tetiklenir; abone servise geri dönse bile kilitlenme olmaz.
public sealed class MacServisi(
    IDepo<Mac> macDeposu,
    IDepo<Takim> takimDeposu,
    ISkorUretici skorUretici,
    IOptions<TurnuvaAyarlari> ayarlar,
    ILogger<MacServisi> gunluk) : IDisposable
{
    private readonly SemaphoreSlim _kilit = new(1, 1);

    // Bir maçın sonucu kaydedilince tetiklenir (4. hafta: olay).
    public event EventHandler<MacOynandiBilgisi>? MacOynandi;

    public Task<IReadOnlyList<Mac>> ListeleAsync(CancellationToken iptal = default)
        => macDeposu.OkuAsync(iptal);

    public async Task<Sonuc<Mac>> SonucGirAsync(int macId, int evGol, int depGol, CancellationToken iptal = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(evGol);
        ArgumentOutOfRangeException.ThrowIfNegative(depGol);

        Mac oynanan;
        await _kilit.WaitAsync(iptal);
        try
        {
            var maclar = (await macDeposu.OkuAsync(iptal)).ToList();
            int sira = maclar.FindIndex(m => m.Id == macId);

            if (sira < 0)
                return new Hatali<Mac>($"{macId} numaralı maç bulunamadı.");

            if (maclar[sira].Oynandi)
                return new Hatali<Mac>($"{macId} numaralı maç zaten oynanmış.");

            oynanan = maclar[sira] with { EvGol = evGol, DepGol = depGol };
            maclar[sira] = oynanan;
            await macDeposu.YazAsync(maclar, iptal);
        }
        finally
        {
            _kilit.Release();
        }

        MacOynandiBildir(oynanan);
        return new Basarili<Mac>(oynanan);
    }

    public async Task<Sonuc<Mac>> SimuleEtAsync(int macId, CancellationToken iptal = default)
    {
        var maclar = await macDeposu.OkuAsync(iptal);
        var mac = maclar.FirstOrDefault(m => m.Id == macId);
        if (mac is null)
            return new Hatali<Mac>($"{macId} numaralı maç bulunamadı.");

        var takimlar = await takimDeposu.OkuAsync(iptal);
        if (!TakimlariBul(mac, takimlar, out var ev, out var dep))
            return new Hatali<Mac>($"{macId} numaralı maçın takımları bulunamadı.");

        var (evGol, depGol) = skorUretici.Uret(ev, dep);
        return await SonucGirAsync(macId, evGol, depGol, iptal);
    }

    // Haftanın henüz oynanmamış bütün maçlarını simüle eder (12. hafta: üretici-tüketici).
    //
    // Üretici maçların skorlarını üretip kanala yazar; tüketici skorları geldikçe sırayla
    // kaydeder ve MacOynandi olayını tetikler. Böylece sonuçlar hafta bitmeden ekrana düşer,
    // depoyu tek bir okuyucu (tüketici) yazar ve sınırlı kanal üreticiyi yavaş tüketiciye
    // karşı yavaşlatır. Skoru tek üretici ürettiği için Random paylaşılmaz.
    public async Task<Sonuc<IReadOnlyList<Mac>>> HaftayiSimuleEtAsync(int hafta, CancellationToken iptal = default)
    {
        // Önce planla: oynanacak maçlar ve takımları. Eksik varsa hiçbir maç oynanmaz.
        var macOkuma = macDeposu.OkuAsync(iptal);
        var takimOkuma = takimDeposu.OkuAsync(iptal);
        await Task.WhenAll(macOkuma, takimOkuma);
        var takimlar = await takimOkuma;

        var plan = new List<(Mac Mac, Takim Ev, Takim Dep)>();
        foreach (var mac in (await macOkuma).Where(m => m.Hafta == hafta && !m.Oynandi))
        {
            if (!TakimlariBul(mac, takimlar, out var ev, out var dep))
                return new Hatali<IReadOnlyList<Mac>>($"{mac.Id} numaralı maçın takımları bulunamadı.");
            plan.Add((mac, ev, dep));
        }

        if (plan.Count == 0)
            return new Hatali<IReadOnlyList<Mac>>($"{hafta}. haftada oynanacak maç yok.");

        var kaydedilenler = new List<Mac>();
        await UreticiTuketiciCalistirAsync(plan, kaydedilenler, iptal);

        // Kanaldan geliş sırası değil, maç numarası sırasıyla dön
        return kaydedilenler.Count == 0
            ? new Hatali<IReadOnlyList<Mac>>($"{hafta}. haftada oynanacak maç yok.")
            : new Basarili<IReadOnlyList<Mac>>([.. kaydedilenler.OrderBy(m => m.Id)]);
    }

    private const int KanalKapasitesi = 8;

    private sealed record Skor(int MacId, int EvGol, int DepGol);

    private async Task UreticiTuketiciCalistirAsync(
        List<(Mac Mac, Takim Ev, Takim Dep)> plan, List<Mac> kaydedilenler, CancellationToken iptal)
    {
        var kanal = Channel.CreateBounded<Skor>(new BoundedChannelOptions(KanalKapasitesi)
        {
            SingleReader = true,
            SingleWriter = true,
            FullMode = BoundedChannelFullMode.Wait,
        });

        // Taraflardan biri hata alırsa öbürü kanalda sonsuza dek beklemesin diye ortak iptal
        using var ortakIptal = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        Exception? ilkHata = null;

        async Task Calistir(Func<CancellationToken, Task> gorev)
        {
            try
            {
                await gorev(ortakIptal.Token);
            }
            catch (OperationCanceledException) when (ortakIptal.IsCancellationRequested && !iptal.IsCancellationRequested)
            {
                // Öbür taraf başarısız oldu; gerçek hata orada kaydedildi
            }
            catch (Exception hata)
            {
                Interlocked.CompareExchange(ref ilkHata, hata, null);
                await ortakIptal.CancelAsync();
            }
        }

        await Task.WhenAll(
            Calistir(ct => SkorlariUretAsync(plan, kanal.Writer, ct)),
            Calistir(ct => SkorlariKaydetAsync(kanal.Reader, kaydedilenler, ct)));

        if (ilkHata is not null)
            ExceptionDispatchInfo.Capture(ilkHata).Throw();
        iptal.ThrowIfCancellationRequested();
    }

    private async Task SkorlariUretAsync(
        List<(Mac Mac, Takim Ev, Takim Dep)> plan, ChannelWriter<Skor> yazar, CancellationToken iptal)
    {
        try
        {
            foreach (var (mac, ev, dep) in plan)
            {
                var (evGol, depGol) = skorUretici.Uret(ev, dep);
                await yazar.WriteAsync(new Skor(mac.Id, evGol, depGol), iptal);
            }
        }
        finally
        {
            yazar.TryComplete();   // tüketici, kanal kapanınca döngüden çıkar
        }
    }

    private async Task SkorlariKaydetAsync(ChannelReader<Skor> okuyucu, List<Mac> kaydedilenler, CancellationToken iptal)
    {
        await foreach (var skor in okuyucu.ReadAllAsync(iptal))
        {
            // SonucGirAsync kilidi alır, kaydeder ve olayı tetikler; maç bu arada
            // başkası tarafından oynanmışsa Hatali döner ve atlanır.
            if (await SonucGirAsync(skor.MacId, skor.EvGol, skor.DepGol, iptal) is Basarili<Mac>(var mac))
                kaydedilenler.Add(mac);
        }
    }

    public void Dispose() => _kilit.Dispose();

    // Oynanmış bir maçtan iki takımın puanını çıkarır; puan değerleri ayarlardan gelir.
    public (int EvPuani, int DepPuani) PuanlariHesapla(Mac mac)
    {
        ArgumentNullException.ThrowIfNull(mac);
        var ayar = ayarlar.Value;

        return mac switch
        {
            { EvGol: int e, DepGol: int d } when e > d => (ayar.GalibiyetPuani, 0),
            { EvGol: int e, DepGol: int d } when e < d => (0, ayar.GalibiyetPuani),
            { EvGol: not null, DepGol: not null } => (ayar.BeraberlikPuani, ayar.BeraberlikPuani),
            _ => throw new InvalidOperationException("Oynanmamış maçın puanı hesaplanamaz."),
        };
    }

    private void MacOynandiBildir(Mac mac)
    {
        gunluk.LogInformation("{Ev} {EvGol}-{DepGol} {Dep}", mac.Ev, mac.EvGol, mac.DepGol, mac.Deplasman);
        MacOynandi?.Invoke(this, new MacOynandiBilgisi(mac));
    }

    private static bool TakimlariBul(Mac mac, IReadOnlyList<Takim> takimlar, out Takim ev, out Takim dep)
    {
        var evTakim = takimlar.FirstOrDefault(t => t.Ad == mac.Ev);
        var depTakim = takimlar.FirstOrDefault(t => t.Ad == mac.Deplasman);
        ev = evTakim!;
        dep = depTakim!;
        return evTakim is not null && depTakim is not null;
    }
}
