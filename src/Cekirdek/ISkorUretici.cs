namespace Cekirdek;

// Maç simülasyonundaki rastgeleliğin tek kapısı. Uygulamada güce göre rastgele
// skor üretilir; testlerde sabit skor veren sahte bir sürüm verilir.
public interface ISkorUretici
{
    (int EvGol, int DepGol) Uret(Takim ev, Takim deplasman);
}
