using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cekirdek;

// Lig aşaması fikstürü (gerçek format): MacSayisi hafta sürer, her takım her
// hafta tam bir maç oynar; MacSayisi farklı rakiple, yarısı evinde yarısı
// deplasmanda.
//
// Eşzamanlılık (12. hafta): "fikstür var mı?" kontrolü ile yazma arasına başka bir çağrı
// girerse iki fikstür birden oluşabilirdi; kilit bunu önler.
public sealed class FiksturServisi(
    IDepo<Takim> takimDeposu,
    IDepo<Mac> macDeposu,
    IOptions<TurnuvaAyarlari> ayarlar,
    ILogger<FiksturServisi> gunluk) : IDisposable
{
    private readonly SemaphoreSlim _kilit = new(1, 1);

    public async Task<Sonuc<IReadOnlyList<Mac>>> OlusturAsync(CancellationToken iptal = default)
    {
        var ayar = ayarlar.Value;

        await _kilit.WaitAsync(iptal);
        try
        {
            return await OlusturKilitliAsync(ayar, iptal);
        }
        finally
        {
            _kilit.Release();
        }
    }

    public void Dispose() => _kilit.Dispose();

    private async Task<Sonuc<IReadOnlyList<Mac>>> OlusturKilitliAsync(TurnuvaAyarlari ayar, CancellationToken iptal)
    {
        var takimOkuma = takimDeposu.OkuAsync(iptal);
        var macOkuma = macDeposu.OkuAsync(iptal);
        await Task.WhenAll(takimOkuma, macOkuma);
        var takimlar = await takimOkuma;
        var mevcutMaclar = await macOkuma;

        // Yanlış durum: fikstür bir kez kurulur
        if (mevcutMaclar.Count > 0)
            throw new InvalidOperationException("Fikstür zaten oluşturulmuş.");

        // Olağan başarısızlıklar
        if (ayar.MacSayisi <= 0 || ayar.MacSayisi % 2 != 0)
            return new Hatali<IReadOnlyList<Mac>>("Maç sayısı pozitif ve çift olmalı (yarısı evde, yarısı deplasmanda).");

        if (ayar.MacSayisi >= ayar.TakimSayisi)
            return new Hatali<IReadOnlyList<Mac>>("Maç sayısı, takım sayısından küçük olmalı; yoksa farklı rakip yetmez.");

        if (ayar.TakimSayisi % 2 != 0)
            return new Hatali<IReadOnlyList<Mac>>("Takım sayısı çift olmalı; her hafta her takım bir maç oynar.");

        if (takimlar.Count != ayar.TakimSayisi)
            return new Hatali<IReadOnlyList<Mac>>($"{ayar.TakimSayisi} takım gerekli, {takimlar.Count} takım var.");

        var maclar = Eslestir(takimlar, ayar.MacSayisi);
        await macDeposu.YazAsync(maclar, iptal);
        gunluk.LogInformation("Fikstür oluşturuldu: {TakimSayisi} takım, {MacSayisi} maç", takimlar.Count, maclar.Count);

        return new Basarili<IReadOnlyList<Mac>>(maclar);
    }

    // 1) Çember yöntemiyle (round-robin) n-1 turluk bir turnuva kurulur; her tur,
    //    bütün takımları ikişer ikişer eşleştirir ve turlar birbirinden farklı
    //    çiftler içerir. İlk MacSayisi tur alınır: bu "hafta"dır.
    // 2) Ev/deplasman, her takımın ev sayısı = deplasman sayısı olacak biçimde
    //    seçilir: çiftlerin kurduğu ağ üzerinde kapalı yollar boyunca yürünür ve
    //    her maç yürüyüş yönünde (ev -> deplasman) yazılır. Her takımın
    //    derecesi çift olduğundan giren kenar sayısı çıkana eşit olur.
    private static List<Mac> Eslestir(IReadOnlyList<Takim> takimlar, int macSayisi)
    {
        int n = takimlar.Count;
        var cizelge = new List<(int Hafta, int A, int B)>();

        for (int tur = 0; tur < macSayisi; tur++)
        {
            cizelge.Add((tur + 1, n - 1, tur));
            for (int m = 1; m <= (n - 2) / 2; m++)
                cizelge.Add((tur + 1, (tur + m) % (n - 1), (tur - m + n - 1) % (n - 1)));
        }

        var yonlu = YonlendirDengeli(n, cizelge);

        return [.. yonlu.Select((c, sira) =>
            new Mac(sira + 1, takimlar[c.Ev].Ad, takimlar[c.Dep].Ad, null, null, c.Hafta))];
    }

    // Her düğümün derecesi çift olan bir ağda kenarları, her düğümde giren ve
    // çıkan kenar sayısı eşit olacak biçimde yönlendirir.
    private static List<(int Hafta, int Ev, int Dep)> YonlendirDengeli(
        int dugumSayisi, List<(int Hafta, int A, int B)> kenarlar)
    {
        var komsu = new List<int>[dugumSayisi];
        for (int i = 0; i < dugumSayisi; i++)
            komsu[i] = [];
        for (int k = 0; k < kenarlar.Count; k++)
        {
            komsu[kenarlar[k].A].Add(k);
            komsu[kenarlar[k].B].Add(k);
        }

        var kullanildi = new bool[kenarlar.Count];
        var yonlendirilen = new (int Hafta, int Ev, int Dep)[kenarlar.Count];

        for (int baslangic = 0; baslangic < dugumSayisi; baslangic++)
        {
            // Kullanılmamış kenarı kalmayana kadar kapalı yürüyüşler yap
            while (KullanilmamisKenar(komsu[baslangic], kullanildi) is int ilk)
            {
                int simdiki = baslangic;
                int kenar = ilk;
                while (true)
                {
                    kullanildi[kenar] = true;
                    var (hafta, a, b) = kenarlar[kenar];
                    int sonraki = a == simdiki ? b : a;
                    yonlendirilen[kenar] = (hafta, simdiki, sonraki);
                    simdiki = sonraki;

                    if (KullanilmamisKenar(komsu[simdiki], kullanildi) is not int devam)
                        break;
                    kenar = devam;
                }
            }
        }

        // Kenarlar zaten hafta sırasıyla eklenmişti; sıra korunur
        return [.. yonlendirilen];
    }

    private static int? KullanilmamisKenar(List<int> kenarlar, bool[] kullanildi)
    {
        foreach (int k in kenarlar)
        {
            if (!kullanildi[k])
                return k;
        }
        return null;
    }
}
