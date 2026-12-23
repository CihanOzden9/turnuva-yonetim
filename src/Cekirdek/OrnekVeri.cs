namespace Cekirdek;

// Denemek için hazır 36 takımlık liste (Şampiyonlar Ligi lig aşaması katılımcıları).
// Güç değerleri gerçek bir ölçü değil, simülasyon için yaklaşık verilmiş örnek sayılardır.
public static class OrnekVeri
{
    public static IReadOnlyList<Takim> Takimlar { get; } =
    [
        new("Real Madrid", "İspanya", 95),
        new("Manchester City", "İngiltere", 94),
        new("Bayern Münih", "Almanya", 93),
        new("Paris Saint-Germain", "Fransa", 92),
        new("Liverpool", "İngiltere", 92),
        new("Inter", "İtalya", 91),
        new("Barcelona", "İspanya", 90),
        new("Arsenal", "İngiltere", 90),
        new("Bayer Leverkusen", "Almanya", 88),
        new("Atlético Madrid", "İspanya", 88),
        new("Borussia Dortmund", "Almanya", 86),
        new("Juventus", "İtalya", 85),
        new("Milan", "İtalya", 84),
        new("Atalanta", "İtalya", 84),
        new("RB Leipzig", "Almanya", 83),
        new("Aston Villa", "İngiltere", 82),
        new("Benfica", "Portekiz", 80),
        new("Sporting", "Portekiz", 80),
        new("Monaco", "Fransa", 78),
        new("Lille", "Fransa", 77),
        new("PSV Eindhoven", "Hollanda", 77),
        new("Feyenoord", "Hollanda", 75),
        new("Celtic", "İskoçya", 72),
        new("Club Brugge", "Belçika", 72),
        new("Bologna", "İtalya", 72),
        new("Girona", "İspanya", 71),
        new("Stuttgart", "Almanya", 71),
        new("Shakhtar Donetsk", "Ukrayna", 68),
        new("Dinamo Zagreb", "Hırvatistan", 66),
        new("Crvena Zvezda", "Sırbistan", 65),
        new("Salzburg", "Avusturya", 65),
        new("Sparta Prag", "Çekya", 62),
        new("Young Boys", "İsviçre", 60),
        new("Brest", "Fransa", 58),
        new("Sturm Graz", "Avusturya", 56),
        new("Slovan Bratislava", "Slovakya", 50),
    ];
}
