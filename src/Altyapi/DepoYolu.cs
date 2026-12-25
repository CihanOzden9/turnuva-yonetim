namespace Altyapi;

// Veri klasörünün yeri, programı hangi klasörden çalıştırdığınıza bağlı olmamalı.
// Göreli bir klasör adı (ör. "veri"), çözüm dosyasının (Proje.slnx) bulunduğu klasöre göre
// çözülür; çözüm dosyası bulunamazsa (yayınlanmış uygulama) programın yanına konur.
public static class DepoYolu
{
    private const string CozumDosyasi = "Proje.slnx";

    public static string Coz(string klasor, string baslangicKlasoru)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(klasor);
        ArgumentException.ThrowIfNullOrWhiteSpace(baslangicKlasoru);

        if (Path.IsPathRooted(klasor))
            return klasor;

        return Path.Combine(CozumKlasoruBul(baslangicKlasoru) ?? baslangicKlasoru, klasor);
    }

    // Başlangıç klasöründen yukarı doğru çıkarak çözüm dosyasını arar
    private static string? CozumKlasoruBul(string baslangicKlasoru)
    {
        for (var klasor = new DirectoryInfo(baslangicKlasoru); klasor is not null; klasor = klasor.Parent)
        {
            if (File.Exists(Path.Combine(klasor.FullName, CozumDosyasi)))
                return klasor.FullName;
        }
        return null;
    }
}
