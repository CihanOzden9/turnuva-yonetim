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

    // Haftanın henüz oynanmamış bütün maçlarını simüle eder; depo bir kez yazılır.
    public async Task<Sonuc<IReadOnlyList<Mac>>> HaftayiSimuleEtAsync(int hafta, CancellationToken iptal = default)
    {
        var oynananlar = new List<Mac>();
        await _kilit.WaitAsync(iptal);
        try
        {
            var macOkuma = macDeposu.OkuAsync(iptal);
            var takimOkuma = takimDeposu.OkuAsync(iptal);
            await Task.WhenAll(macOkuma, takimOkuma);
            var maclar = (await macOkuma).ToList();
            var takimlar = await takimOkuma;

            for (int i = 0; i < maclar.Count; i++)
            {
                var mac = maclar[i];
                if (mac.Hafta != hafta || mac.Oynandi)
                    continue;

                if (!TakimlariBul(mac, takimlar, out var ev, out var dep))
                    return new Hatali<IReadOnlyList<Mac>>($"{mac.Id} numaralı maçın takımları bulunamadı.");

                var (evGol, depGol) = skorUretici.Uret(ev, dep);
                maclar[i] = mac with { EvGol = evGol, DepGol = depGol };
                oynananlar.Add(maclar[i]);
            }

            if (oynananlar.Count == 0)
                return new Hatali<IReadOnlyList<Mac>>($"{hafta}. haftada oynanacak maç yok.");

            await macDeposu.YazAsync(maclar, iptal);
        }
        finally
        {
            _kilit.Release();
        }

        foreach (var mac in oynananlar)
            MacOynandiBildir(mac);

        return new Basarili<IReadOnlyList<Mac>>(oynananlar);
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
