namespace Cekirdek;

// Takımın gücüyle orantılı beklenen gol sayısından Poisson dağılımıyla skor üretir.
// Random dışarıdan verilir; testte tohumlu bir Random kullanılabilir.
public sealed class GucTabanliSkorUretici(Random rastgele) : ISkorUretici
{
    private const double ToplamBeklenenGol = 2.8;
    private const double EvSahibiAvantaji = 0.2;

    public (int EvGol, int DepGol) Uret(Takim ev, Takim deplasman)
    {
        ArgumentNullException.ThrowIfNull(ev);
        ArgumentNullException.ThrowIfNull(deplasman);

        double evPayi = (double)ev.Guc / (ev.Guc + deplasman.Guc);
        double evBeklenen = (ToplamBeklenenGol * evPayi) + EvSahibiAvantaji;
        double depBeklenen = ToplamBeklenenGol * (1 - evPayi);

        return (Poisson(evBeklenen), Poisson(depBeklenen));
    }

    // Knuth yöntemi
    private int Poisson(double ortalama)
    {
        double sinir = Math.Exp(-ortalama);
        int k = 0;
        double p = 1;
        do
        {
            k++;
            p *= rastgele.NextDouble();
        }
        while (p > sinir);
        return k - 1;
    }
}
