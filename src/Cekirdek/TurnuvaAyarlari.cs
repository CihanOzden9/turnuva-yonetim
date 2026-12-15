namespace Cekirdek;

// Turnuva kuralları kodda değil appsettings.json'ın "Turnuva" bölümünde durur;
// kural değişince yalnızca ayar değişir.
public sealed class TurnuvaAyarlari
{
    public int TakimSayisi { get; init; } = 36;
    public int MacSayisi { get; init; } = 8;
    public int GalibiyetPuani { get; init; } = 3;
    public int BeraberlikPuani { get; init; } = 1;
    public int DogrudanTur { get; init; } = 8;
    public int PlayOffSon { get; init; } = 24;
}
