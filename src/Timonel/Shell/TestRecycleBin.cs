#if DEBUG
using Timonel.Core.Cleanup;

namespace Timonel.Shell;

/// <summary>Una papelera de mentira para los UI tests: la de verdad es de quien los lanza.</summary>
internal sealed class TestRecycleBin(string folder) : IRecycleBin
{
    /// <summary>Mientras exista, la papelera no contesta: así da tiempo a cancelar.</summary>
    private readonly string _brake = folder + ".espera";

    public CleanupAmount Measure()
    {
        while (File.Exists(_brake)) Thread.Sleep(50);
        return Directory.Exists(folder)
            ? new CleanupAmount((ulong)new DirectoryInfo(folder).EnumerateFiles().Sum(f => f.Length), Directory.GetFiles(folder).Length)
            : default;
    }

    public bool Empty()
    {
        Directory.Delete(folder, recursive: true);
        return true;
    }

    public RecycleResult Send(string path)
    {
        Directory.CreateDirectory(folder);
        string target = Path.Combine(folder, Path.GetFileName(path));
        if (Directory.Exists(path)) Directory.Move(path, target);
        else File.Move(path, target);
        return RecycleResult.Sent;
    }
}
#endif
