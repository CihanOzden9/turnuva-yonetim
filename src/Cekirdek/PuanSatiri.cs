namespace Cekirdek;

// Puan tablosunun bir satırı: oynanan, galibiyet, beraberlik, mağlubiyet,
// atılan gol, yenilen gol ve puan.
public sealed record PuanSatiri(Takim Takim, int O, int G, int B, int M, int AG, int YG, int Puan)
{
    public int Averaj => AG - YG;
}
