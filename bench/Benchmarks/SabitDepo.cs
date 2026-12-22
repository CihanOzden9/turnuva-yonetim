using Cekirdek;

namespace Benchmarks;

// Ölçümde dosya okuma süresi karışmasın diye hazır listeyi dönen depo.
internal sealed class SabitDepo<T>(IReadOnlyList<T> ogeler) : IDepo<T>
{
    public Task<IReadOnlyList<T>> OkuAsync(CancellationToken iptal = default)
        => Task.FromResult(ogeler);

    public Task YazAsync(IReadOnlyList<T> yeniOgeler, CancellationToken iptal = default)
        => throw new NotSupportedException("Ölçümde yazma yapılmaz.");
}
