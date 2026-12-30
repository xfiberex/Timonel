using Timonel.Core.Storage;
using Timonel.Core.ViewModels;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.Programs;

/// <summary>
/// Avisa de las actualizaciones nuevas sin tener que abrir la página: mira una vez al día y solo cuenta lo que el usuario no
/// ha visto todavía.
/// </summary>
/// <param name="updates">La lista, que es quien pregunta.</param>
/// <param name="settings">Los ajustes.</param>
/// <param name="time">El reloj.</param>
/// <param name="isAsking">Si hay una pregunta abierta: puede ser sobre esa lista, y no puede cambiar debajo de ella.</param>
public sealed class UpdateWatch(UpdatesViewModel updates, AppSettings settings, TimeProvider time, Func<bool> isAsking)
{
    /// <summary>Cada cuánto se consulta.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    /// <summary>Hay algo que contar: el título y el texto del aviso.</summary>
    public event Action<string, string>? Found;

    private bool IsDue
    {
        get
        {
            TimeSpan? since = time.GetUtcNow() - settings.LastUpdateCheck;

            // Una fecha futura es un reloj que se atrasó: esperar a que llegue podría ser no volver a mirar nunca.
            return since is null || since >= Interval || since < TimeSpan.Zero;
        }
    }

    /// <summary>Consulta si toca. Si no es el momento, o winget falla, por ejemplo sin conexión, se vuelve a probar en la próxima llamada.</summary>
    public async Task CheckAsync()
    {
        if (!settings.NotifyUpdates || !IsDue || isAsking()) return;

        IReadOnlyList<ProgramUpdate> news = await updates.CheckAsync();
        if (news.Count > 0) Found?.Invoke(
            news.Count == 1
                ? T("Hay 1 actualización nueva", "1 new update")
                : T($"Hay {news.Count} actualizaciones nuevas", $"{news.Count} new updates"),
            Describe(news));
    }

    private static string Describe(IReadOnlyList<ProgramUpdate> news)
    {
        if (news.Count == 1) return $"{news[0].Name} {news[0].Available}. {T("Está en Programas.", "It’s in Programs.")}";

        return $"{List([.. news.Select(u => u.Name)], shown: 3)}. {T("Están en Programas.", "They’re in Programs.")}";
    }
}
