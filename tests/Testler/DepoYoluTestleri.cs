using Altyapi;

namespace Testler;

public sealed class DepoYoluTestleri : IDisposable
{
    private readonly string _kok =
        Path.Combine(Path.GetTempPath(), "sd329-yol-" + Guid.NewGuid().ToString("N"));

    public DepoYoluTestleri() => Directory.CreateDirectory(_kok);

    [Fact]
    public void Mutlak_yol_oldugu_gibi_kalir()
    {
        string mutlak = Path.Combine(_kok, "baska", "veri");

        Assert.Equal(mutlak, DepoYolu.Coz(mutlak, _kok));
    }

    [Fact]
    public void Goreli_yol_cozum_dosyasinin_klasorune_gore_cozulur()
    {
        File.WriteAllText(Path.Combine(_kok, "Proje.slnx"), "<Solution />");
        string derin = Directory.CreateDirectory(Path.Combine(_kok, "src", "Uygulama", "bin", "Debug")).FullName;

        Assert.Equal(Path.Combine(_kok, "veri"), DepoYolu.Coz("veri", derin));
    }

    [Fact]
    public void Cozum_dosyasi_yoksa_baslangic_klasorune_gore_cozulur()
    {
        string baslangic = Directory.CreateDirectory(Path.Combine(_kok, "yayin")).FullName;

        // _kok ve üstlerinde Proje.slnx bulunmadığı varsayımı: geçici klasör altındayız
        Assert.Equal(Path.Combine(baslangic, "veri"), DepoYolu.Coz("veri", baslangic));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Bos_klasor_adi_ArgumentException_firlatir(string klasor)
    {
        Assert.ThrowsAny<ArgumentException>(() => DepoYolu.Coz(klasor, _kok));
    }

    public void Dispose()
    {
        if (Directory.Exists(_kok))
            Directory.Delete(_kok, recursive: true);
    }
}
