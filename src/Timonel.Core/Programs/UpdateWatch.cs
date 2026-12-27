using Timonel.Core.Storage;
using Timonel.Core.ViewModels;

namespace Timonel.Core.Programs;

/// <summary>
/// Avisa de las actualizaciones nuevas sin tener que abrir la página: mira una vez al día y solo cuenta lo que el usuario no
/// ha visto todavía.
/// </summary>
public sealed class UpdateWatch(UpdatesViewModel updates, AppSettings settings, TimeProvider time)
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

    /// <summary>Consulta si toca. Si winget falla, por ejemplo sin conexión, se vuelve a probar en la próxima llamada.</summary>
    public async Task CheckAsync()
    {
        if (!settings.NotifyUpdates || !IsDue) return;

        IReadOnlyList<ProgramUpdate> news = await updates.CheckAsync();
        if (news.Count > 0) Found?.Invoke(news.Count == 1 ? "Hay 1 actualización nueva" : $"Hay {news.Count} actualizaciones nuevas", Describe(news));
    }

    private static string Describe(IReadOnlyList<ProgramUpdate> news)
    {
        if (news.Count == 1) return $"{news[0].Name} {news[0].Available}. Está en Programas.";

        string names = news.Count <= 3
            ? $"{string.Join(", ", news.Take(news.Count - 1).Select(u => u.Name))} y {news[^1].Name}"
            : $"{string.Join(", ", news.Take(3).Select(u => u.Name))} y {news.Count - 3} más";
        return $"{names}. Están en Programas.";
    }
}
