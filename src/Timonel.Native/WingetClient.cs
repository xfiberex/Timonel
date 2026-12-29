using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Timonel.Core.Programs;
using static Timonel.Core.Text.Texts;

namespace Timonel.Native;

/// <summary>Lanza winget con los permisos del usuario. Cada instalador pide los suyos si los necesita.</summary>
/// <param name="path">El ejecutable de winget.</param>
/// <param name="patience">Cuánto se espera a una consulta. Solo lo cambian las pruebas.</param>
public sealed class WingetClient(string path, TimeSpan? patience = null) : IWinget
{
    /// <summary>De sobra para la primera, que descarga los catálogos: lo normal son unos segundos.</summary>
    private static readonly TimeSpan _patience = TimeSpan.FromMinutes(3);

    private const int NoneFound = unchecked((int)0x8A150014), NoneApplicable = unchecked((int)0x8A15002B);

    /// <summary>
    /// El winget de Windows, por su ruta y no buscándolo en el PATH: ahí podría haber otro programa con ese nombre.
    /// </summary>
    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", "winget.exe");

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProgramUpdate>> GetUpdatesAsync(CancellationToken cancellation)
    {
        WingetResult result = await AskAsync(["upgrade", "--include-unknown", "--accept-source-agreements", "--disable-interactivity"], cancellation);
        if (result.ExitCode is 0 or NoneFound or NoneApplicable) return WingetOutput.ParseUpdates(result.Output);
        throw new WingetException(WingetOutput.ExplainFailure(result));
    }

    /// <inheritdoc />
    public Task<WingetResult> UpdateAsync(ProgramUpdate program, bool silent, IProgress<UpdateProgress> progress, CancellationToken cancellation) =>
        DownloadAndRunAsync(["upgrade", "--include-unknown"], program.Id, program.Source, silent, progress, cancellation);

    /// <inheritdoc />
    public Task<WingetResult> InstallAsync(CatalogueProgram program, bool silent, IProgress<UpdateProgress> progress, CancellationToken cancellation) =>
        DownloadAndRunAsync(["install"], program.Id, program.Source, silent, progress, cancellation);

    /// <inheritdoc />
    public async Task<IReadOnlyList<CatalogueProgram>> SearchAsync(string text, CancellationToken cancellation)
    {
        WingetResult result = await AskAsync(["search", "--query", text, "--accept-source-agreements", "--disable-interactivity"], cancellation);
        if (result.ExitCode is 0 or NoneFound) return WingetOutput.ParseSearch(result.Output);
        throw new WingetException(WingetOutput.ExplainFailure(result));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<InstalledProgram>> GetInstalledAsync(CancellationToken cancellation)
    {
        WingetResult result = await AskAsync(["list", "--accept-source-agreements", "--disable-interactivity"], cancellation);
        if (result.ExitCode is 0 or NoneFound) return WingetOutput.ParseInstalled(result.Output);
        throw new WingetException(WingetOutput.ExplainFailure(result));
    }

    /// <inheritdoc />
    public Task<WingetResult> UninstallAsync(InstalledProgram program, string? version, bool silent)
    {
        var arguments = new List<string>
        {
            "uninstall", "--id", program.Id, "--exact", "--accept-source-agreements", silent ? "--silent" : "--interactive",
        };
        if (version is not null) arguments.AddRange(["--version", version]);
        return RunAsync(arguments, _ => { }, () => false, CancellationToken.None);
    }

    /// <summary>Una consulta. Si winget no contesta, se corta: sin esto, no se podría volver a preguntar hasta cerrar Timonel.</summary>
    private async Task<WingetResult> AskAsync(IReadOnlyList<string> arguments, CancellationToken cancellation)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        limit.CancelAfter(patience ?? _patience);
        try
        {
            return await RunAsync(arguments, _ => { }, () => true, limit.Token);
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            throw new WingetException(T(
                "winget tarda demasiado en contestar. Comprueba la conexión y vuelve a intentarlo.",
                "winget is taking too long to answer. Check your connection and try again."));
        }
    }

    private async Task<WingetResult> DownloadAndRunAsync(
        IReadOnlyList<string> command, string id, string source, bool silent, IProgress<UpdateProgress> progress, CancellationToken cancellation)
    {
        // --exact: sin él, el Id es una búsqueda y podría dar con otro programa que lo contenga.
        var arguments = new List<string>(command)
        {
            "--id", id, "--exact", "--accept-source-agreements", "--accept-package-agreements", silent ? "--silent" : "--interactive",
        };
        if (source.Length > 0) arguments.AddRange(["--source", source]);

        var tracker = new PhaseTracker();
        var last = new UpdateProgress(UpdatePhase.Preparing, null);
        return await RunAsync(
            arguments,
            line =>
            {
                UpdateProgress now = tracker.Read(line);

                // winget redibuja su barra muchas veces por segundo: solo se avisa de lo que se vería distinto.
                if (now.Phase == last.Phase && (now.Percent is null || (int?)now.Percent == (int?)last.Percent)) return;
                last = now;
                progress.Report(now);
            },
            () => tracker.Phase != UpdatePhase.Installing,
            cancellation);
    }

    /// <summary>Ejecuta winget hasta el final.</summary>
    /// <param name="arguments">Los argumentos.</param>
    /// <param name="onLine">Recibe cada línea, también las del progreso, que acaban en un retorno sin salto.</param>
    /// <param name="canStop">Si se puede cortar ahora mismo sin dejar nada a medias.</param>
    /// <param name="cancellation">Pide cortarlo.</param>
    private async Task<WingetResult> RunAsync(
        IReadOnlyList<string> arguments, Action<string> onLine, Func<bool> canStop, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        var start = new ProcessStartInfo(path, arguments)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        using Process process = Start(start);
        bool stopped = false;
        await using CancellationTokenRegistration registration = cancellation.Register(() =>
        {
            if (!canStop()) return;
            stopped = true;
            Kill(process);
        });

        Task<string> errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
        string output = await ReadAsync(process.StandardOutput, onLine);
        await process.WaitForExitAsync(CancellationToken.None);
        if (stopped) throw new OperationCanceledException(cancellation);
        return new WingetResult(process.ExitCode, output + await errors);
    }

    private static Process Start(ProcessStartInfo start)
    {
        try
        {
            return Process.Start(start)!;
        }
        catch (Win32Exception)
        {
            throw new WingetException(T(
                "No se encuentra winget. Instala o actualiza «Instalador de aplicación» desde Microsoft Store.",
                "Can’t find winget. Install or update “App Installer” from Microsoft Store."));
        }
    }

    private static void Kill(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or AggregateException)
        {
            // Terminó justo antes.
        }
    }

    private static async Task<string> ReadAsync(StreamReader reader, Action<string> onLine)
    {
        var output = new StringBuilder();
        var line = new StringBuilder();
        char[] buffer = new char[4096];
        int read;
        while ((read = await reader.ReadAsync(buffer)) > 0)
        {
            foreach (char c in buffer.AsSpan(0, read))
            {
                if (c is not ('\n' or '\r'))
                {
                    line.Append(c);
                    continue;
                }

                if (line.Length == 0) continue;

                // Un \r\n acaba la línea en el \r; el \n que sigue ya la encuentra vacía.
                string text = line.ToString();
                line.Clear();
                onLine(text);

                // El progreso se redibuja sin parar y no sirve para nada después.
                if (WingetOutput.ParsePercent(text) is null) output.Append(text).Append('\n');
            }
        }

        if (line.Length > 0) onLine(line.ToString());
        return output.Append(line).ToString();
    }
}
