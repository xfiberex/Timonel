namespace Timonel.Core.Processes;

/// <summary>
/// El atajo global cierra sin preguntar, así que hace falta pulsarlo dos veces: la primera avisa y la segunda, si llega a
/// tiempo, actúa.
/// </summary>
public sealed class DoublePress(TimeProvider time)
{
    /// <summary>Da para leer el aviso y decidir. Con más, una pulsación olvidada dejaría armado un cierre.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromSeconds(3);

    private long? _armed;

    /// <summary>Anota una pulsación y devuelve si toca actuar.</summary>
    public bool Press()
    {
        long now = time.GetTimestamp();
        bool fires = _armed is { } since && time.GetElapsedTime(since, now) <= Window;

        // Actuar consume lo armado: una tercera pulsación vuelve a empezar.
        _armed = fires ? null : now;
        return fires;
    }

    /// <summary>Olvida la primera pulsación.</summary>
    public void Reset() => _armed = null;
}
