using Timonel.Core.Storage;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.Programs;

/// <summary>Abre un lote como administrador.</summary>
public interface IElevatedWinget
{
    /// <summary>
    /// Si en esta cuenta sirve de algo. Con una que no es de administrador, el permiso lo daría otra persona y los programas
    /// acabarían instalados para ella.
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>Pide permiso y deja el lote listo, sin empezar ningún programa.</summary>
    /// <exception cref="PermissionDeniedException">El usuario no dio permiso.</exception>
    /// <exception cref="WingetException">Dio permiso, pero el proceso no contesta.</exception>
    Task<IElevatedBatch> OpenAsync(ProgramVerb verb, bool isSilent, IReadOnlyList<string> ids);
}

/// <summary>Un lote con permiso. Al soltarlo, termina lo que tenga a medias y no empieza nada más.</summary>
public interface IElevatedBatch : IAsyncDisposable
{
    /// <summary>Trabaja sobre uno de los programas con los que se abrió, con las reglas de <see cref="IWinget.UpdateAsync"/>.</summary>
    /// <exception cref="OperationCanceledException">Se cortó a tiempo.</exception>
    Task<WingetResult> RunAsync(string id, IProgress<UpdateProgress> progress, CancellationToken cancellation);
}

/// <summary>El usuario contestó que no a la pregunta de Windows.</summary>
public sealed class PermissionDeniedException() : OperationCanceledException(T("No diste permiso de administrador.", "You didn’t give administrator permission."));

/// <summary>Decide qué programas de un trabajo van juntos con un solo permiso, si el usuario lo tiene encendido.</summary>
public sealed class SinglePermission(IElevatedWinget elevated, AppSettings settings)
{
    /// <summary>Qué va a preguntar Windows al trabajar con unos programas.</summary>
    public string Describe(IEnumerable<(string Id, string Source)> programs) => Choose(programs).Count > 0
        ? T("Windows te pedirá permiso una sola vez, al empezar", "Windows will ask for your permission only once, at the start")
        : T("Windows puede pedirte permiso con cada uno", "Windows may ask for your permission for each one");

    /// <summary>Prepara un trabajo. El permiso no se pide hasta el primer programa que lo aproveche.</summary>
    public PermissionBatch Prepare(ProgramVerb verb, IEnumerable<(string Id, string Source)> programs) =>
        new(elevated, verb, settings.SilentUpdates, Choose(programs));

    /// <summary>Solo los de winget: los de Microsoft Store nunca piden permiso. Y con uno solo no hay nada que juntar.</summary>
    private List<string> Choose(IEnumerable<(string Id, string Source)> programs)
    {
        if (!settings.SinglePermission || !elevated.IsAvailable) return [];

        List<string> ids =
        [
            .. programs.Where(p => p.Source == "winget" && ProgramOrder.IsCatalogueId(p.Id)).Select(p => p.Id)
                .Distinct(StringComparer.OrdinalIgnoreCase).Take(ProgramOrder.MaxPrograms),
        ];
        return ids.Count > 1 ? ids : [];
    }
}

/// <summary>Un trabajo en el que unos programas van con permiso de administrador y los demás por el camino normal.</summary>
public sealed class PermissionBatch(IElevatedWinget elevated, ProgramVerb verb, bool isSilent, IReadOnlyList<string> ids) : IAsyncDisposable
{
    private IElevatedBatch? _batch;

    /// <summary>Trabaja sobre un programa.</summary>
    /// <param name="id">Su identificador.</param>
    /// <param name="normal">Cómo se haría sin el permiso común.</param>
    /// <param name="progress">Recibe el avance.</param>
    /// <param name="cancellation">Pide parar.</param>
    public async Task<WingetResult> RunAsync(
        string id, Func<Task<WingetResult>> normal, IProgress<UpdateProgress> progress, CancellationToken cancellation)
    {
        if (!ids.Contains(id, StringComparer.OrdinalIgnoreCase)) return await normal();

        _batch ??= await elevated.OpenAsync(verb, isSilent, ids);
        WingetResult result = await _batch.RunAsync(id, progress, cancellation);

        // Algunos instaladores, los que solo son para un usuario, se niegan a correr como administrador.
        return result.RefusesAdministrator ? await normal() : result;
    }

    public ValueTask DisposeAsync() => _batch?.DisposeAsync() ?? ValueTask.CompletedTask;
}
