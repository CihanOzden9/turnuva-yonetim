using System.Text.Json.Serialization;

namespace Cekirdek;

// Fikstürdeki bir maç. Skorlar maç oynanana kadar null'dır.
public sealed record Mac(int Id, string Ev, string Deplasman, int? EvGol, int? DepGol, int Hafta)
{
    [JsonIgnore]
    public bool Oynandi => EvGol is not null && DepGol is not null;
}
