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

    public Task<IReadOnlyList<ProgramUpdate>> GetUpdatesAsync(CancellationToken cancellation) => Answer(Updates);

    public Task<IReadOnlyList<CatalogueProgram>> SearchAsync(string text, CancellationToken cancellation) => Answer(Catalogue);

    public Task<IReadOnlyList<InstalledProgram>> GetInstalledAsync(CancellationToken cancellation) => Answer(Installed);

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
