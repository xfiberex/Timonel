using Timonel.Core.Programs;

namespace Timonel.Tests;

/// <summary>Un winget de mentira: contesta lo que se le diga y anota lo que se le pide.</summary>
internal sealed class FakeWinget : IWinget
{
    public IReadOnlyList<ProgramUpdate> Updates { get; set; } = [];

    public IReadOnlyList<CatalogueProgram> Catalogue { get; set; } = [];

    public IReadOnlyList<InstalledProgram> Installed { get; set; } = [];

    /// <summary>Si no es <c>null</c>, las consultas fallan con este mensaje.</summary>
    public string? Problem { get; set; }

    /// <summary>Cómo acaba cada programa; los que no estén, bien.</summary>
    public Dictionary<string, WingetResult> Results { get; } = [];

    public List<string> Asked { get; } = [];

    public Action? During { get; set; }

    /// <summary>Cuántas veces se ha preguntado qué hay instalado.</summary>
    public int Listed { get; private set; }

    /// <summary>Si no es <c>null</c>, esa consulta no contesta hasta que termine.</summary>
    public Task? Listing { get; set; }

    public Task<IReadOnlyList<ProgramUpdate>> GetUpdatesAsync(CancellationToken cancellation) => Answer(Updates);

    public Task<IReadOnlyList<CatalogueProgram>> SearchAsync(string text, CancellationToken cancellation) => Answer(Catalogue);

    public async Task<IReadOnlyList<InstalledProgram>> GetInstalledAsync(CancellationToken cancellation)
    {
        Listed++;
        if (Listing is { } wait) await wait;
        return await Answer(Installed);
    }

    public Task<WingetResult> UpdateAsync(ProgramUpdate program, bool silent, IProgress<UpdateProgress> progress, CancellationToken cancellation) =>
        Work(program.Id);

    public Task<WingetResult> InstallAsync(CatalogueProgram program, bool silent, IProgress<UpdateProgress> progress, CancellationToken cancellation) =>
        Work(program.Id);

    public Task<WingetResult> UninstallAsync(InstalledProgram program, string? version, bool silent) =>
        Work(version is null ? program.Id : $"{program.Id} {version}");

    private Task<IReadOnlyList<T>> Answer<T>(IReadOnlyList<T> answer) =>
        Problem is null ? Task.FromResult(answer) : throw new WingetException(Problem);

    private Task<WingetResult> Work(string id)
    {
        Asked.Add(id);
        During?.Invoke();
        return Task.FromResult(Results.GetValueOrDefault(id, new WingetResult(0, "")));
    }
}

/// <summary>Un permiso de administrador de mentira.</summary>
internal sealed class FakeElevatedWinget : IElevatedWinget, IElevatedBatch
{
    public bool IsAvailable { get; init; } = true;

    /// <summary>Si el usuario contesta que no.</summary>
    public bool IsDenied { get; set; }

    public Dictionary<string, WingetResult> Results { get; } = [];

    /// <summary>Con qué se abrió cada lote.</summary>
    public List<string> Opened { get; } = [];

    public List<string> Asked { get; } = [];

    public int Released { get; private set; }

    public Task<IElevatedBatch> OpenAsync(ProgramVerb verb, bool isSilent, IReadOnlyList<string> ids)
    {
        if (IsDenied) throw new PermissionDeniedException();
        Opened.Add($"{verb} {string.Join(' ', ids)}");
        return Task.FromResult<IElevatedBatch>(this);
    }

    public Task<WingetResult> RunAsync(string id, IProgress<UpdateProgress> progress, CancellationToken cancellation)
    {
        Asked.Add(id);
        return Task.FromResult(Results.GetValueOrDefault(id, new WingetResult(0, "")));
    }

    public ValueTask DisposeAsync()
    {
        Released++;
        return ValueTask.CompletedTask;
    }
}
