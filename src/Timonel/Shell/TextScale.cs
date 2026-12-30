using Microsoft.UI.Dispatching;
using Windows.UI.ViewManagement;

namespace Timonel.Shell;

/// <summary>El tamaño de texto que se elige en la accesibilidad de Windows: de 1 a 2,25. WinUI agranda las letras, pero no los anchos escritos a mano.</summary>
internal static class TextScale
{
    private static readonly UISettings _settings = new();

    public static double Factor => _settings.TextScaleFactor;

    /// <summary>Llama ahora y cada vez que cambie, en el hilo de la interfaz.</summary>
    public static void Follow(DispatcherQueue queue, Action<double> apply)
    {
        apply(Factor);
        _settings.TextScaleFactorChanged += (_, _) => queue.TryEnqueue(() => apply(Factor));
    }
}
