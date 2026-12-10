using Cekirdek;

namespace Testler;

// IDepo<T>'nin testler için sahte sürümü: kayıtları dosyaya değil
// bellekteki bir listeye yazar.
public sealed class BellekDepo<T> : IDepo<T>
{
    private List<T> _ogeler = [];

    public Task<IReadOnlyList<T>> OkuAsync(CancellationToken iptal = default)
    {
        iptal.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<T>>(_ogeler.ToList());
    }

    public Task YazAsync(IReadOnlyList<T> ogeler, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(ogeler);
        iptal.ThrowIfCancellationRequested();
        _ogeler = [.. ogeler];
        return Task.CompletedTask;
    }
}
