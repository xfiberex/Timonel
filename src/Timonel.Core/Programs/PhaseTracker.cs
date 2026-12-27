namespace Timonel.Core.Programs;

/// <summary>
/// Deduce en qué punto está winget por lo que va escribiendo, sin leer sus palabras, que cambian con el idioma: primero
/// escribe la dirección de descarga, después el progreso y, cuando vuelve a escribir texto, el instalador ya está en marcha.
/// </summary>
/// <remarks>Ante la duda dice que ya instala, que es lo prudente: entonces cancelar no corta nada.</remarks>
public sealed class PhaseTracker
{
    private bool _hasProgress;

    public UpdatePhase Phase { get; private set; }

    /// <summary>Anota una línea y devuelve el avance.</summary>
    public UpdateProgress Read(string line)
    {
        if (WingetOutput.ParsePercent(line) is { } percent)
        {
            // Las condiciones de licencia también llevan direcciones y texto, y van antes de la descarga de verdad.
            if (!_hasProgress) Phase = UpdatePhase.Downloading;
            _hasProgress = true;
            return new UpdateProgress(Phase, Phase == UpdatePhase.Downloading ? percent : null);
        }

        if (line.Contains("https://", StringComparison.OrdinalIgnoreCase))
        {
            if (Phase == UpdatePhase.Preparing) Phase = UpdatePhase.Downloading;
        }
        else if (Phase == UpdatePhase.Downloading && line.Any(char.IsLetter))
        {
            Phase = UpdatePhase.Installing;
        }

        return new UpdateProgress(Phase, null);
    }
}
