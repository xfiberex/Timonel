namespace Timonel.Core.Processes;

/// <summary>
/// Encuentra procesos de desarrollo olvidados: llevan un rato sin usar CPU y siguen ocupando un puerto. Sin la condición
/// del puerto saldría casi todo, porque un servidor en reposo no gasta nada.
/// </summary>
public sealed class ZombieFinder
{
    /// <summary>Por debajo de esto no está haciendo nada. No es cero: un servidor parado despierta por sus temporizadores.</summary>
    public const double IdleCpu = 0.5;

    private readonly Dictionary<(int Id, long StartTime), TimeSpan> _idleSince = [];

    /// <summary>Anota una lectura y devuelve cuánto lleva parado cada proceso olvidado.</summary>
    /// <param name="processes">Los procesos con su consumo.</param>
    /// <param name="now">Momento de la lectura.</param>
    /// <param name="threshold">Cuánto tiene que llevar parado, o <c>null</c> con la función apagada, que lo olvida todo.</param>
    public IReadOnlyDictionary<(int Id, long StartTime), TimeSpan> Track(
        IReadOnlyList<ProcessUsage> processes, TimeSpan now, TimeSpan? threshold)
    {
        var found = new Dictionary<(int, long), TimeSpan>();
        if (threshold is not { } limit)
        {
            _idleSince.Clear();
            return found;
        }

        var alive = new HashSet<(int, long)>();
        foreach (ProcessUsage process in processes.Where(p => p.Snapshot.Dev is not null))
        {
            (int, long) identity = process.Snapshot.Identity;
            alive.Add(identity);
            if (process.Cpu > IdleCpu)
            {
                _idleSince.Remove(identity);
                continue;
            }

            if (!_idleSince.TryGetValue(identity, out TimeSpan since)) _idleSince[identity] = since = now;
            if (now - since >= limit && process.Snapshot.Ports.Count > 0) found[identity] = now - since;
        }

        foreach ((int, long) gone in _idleSince.Keys.Where(k => !alive.Contains(k)).ToList()) _idleSince.Remove(gone);
        return found;
    }
}
