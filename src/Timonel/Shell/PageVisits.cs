using Microsoft.UI.Xaml;

namespace Timonel.Shell;

/// <summary>
/// Cuándo se entra y se sale de una página. Las páginas se reutilizan, y al irse y volver deprisa WinUI puede avisar de lo segundo
/// antes que de lo primero: aquí cada entrada tiene su salida, y en orden.
/// </summary>
internal static class PageVisits
{
    /// <param name="page">La página.</param>
    /// <param name="enter">Se empieza a ver.</param>
    /// <param name="leave">Se deja de ver.</param>
    public static void Track(FrameworkElement page, Action enter, Action leave)
    {
        bool isIn = false;
        page.Loaded += (_, _) =>
        {
            if (isIn) return;
            isIn = true;
            enter();
        };
        page.Unloaded += (_, _) =>
        {
            // Este aviso es de una salida de la que ya se ha vuelto.
            if (!isIn || page.IsLoaded) return;
            isIn = false;
            leave();
        };
    }
}
