using System.Diagnostics;
using System.Security;
using Microsoft.Win32;
using Timonel.Core.Startup;

namespace Timonel.Native;

/// <summary>
/// Lo que se abre al iniciar sesión: el registro, las carpetas Inicio, las aplicaciones de la Store y las tareas programadas.
/// No mira los servicios.
/// </summary>
/// <param name="user">La raíz del registro del usuario.</param>
/// <param name="machine">La raíz del registro del equipo.</param>
/// <param name="userFolder">La carpeta Inicio del usuario.</param>
/// <param name="machineFolder">La carpeta Inicio común.</param>
/// <param name="tasks">Las tareas programadas, o <c>null</c> para no mirarlas.</param>
/// <param name="elevate">Lleva un encargo al proceso elevado.</param>
public sealed class StartupList(
    RegistryKey user, RegistryKey machine, string userFolder, string machineFolder, ILogonTasks? tasks,
    Func<StartupCommand, StartupExit> elevate) : IStartupList
{
    private const string Windows = @"Microsoft\Windows\CurrentVersion";
    private const string Approved = $@"Software\{Windows}\Explorer\StartupApproved";

    /// <summary>Dónde están las entradas y las marcas de este usuario.</summary>
    internal const string UserRun = $@"Software\{Windows}\Run", UserMarks = $@"{Approved}\Run";

    /// <summary>La de este equipo.</summary>
    /// <param name="ownerWindow">La ventana de la app, para que la pregunta de Windows salga delante de ella.</param>
    public static StartupList OfThisComputer(Func<nint> ownerWindow) => new(
        Registry.CurrentUser, Registry.LocalMachine,
        Environment.GetFolderPath(Environment.SpecialFolder.Startup), Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup),
        new LogonTasks(),
        command =>
        {
            int? exit = Elevation.Run(command.ToArguments(), ownerWindow(), out bool isCancelled);
            return isCancelled ? StartupExit.Cancelled
                : exit is { } code && Enum.IsDefined((StartupExit)code) ? (StartupExit)code
                : StartupExit.Refused;
        });

    /// <summary>Si la app se abrió para esto.</summary>
    public static bool IsRequested(IReadOnlyList<string> arguments) => arguments.Count > 0 && arguments[0] == StartupCommand.Switch;

    /// <summary>El lado elevado: hace el encargo de la línea de comandos y devuelve el código de salida.</summary>
    public StartupExit Run(IReadOnlyList<string> arguments)
    {
        if (StartupCommand.Parse(arguments) is not { } command) return StartupExit.BadRequest;
        if (command.Source == StartupSource.Task) return SetTask(command.Key, command.IsEnabled) ?? StartupExit.Refused;

        // Solo lo que ya está en la lista: así no se puede escribir cualquier nombre en el registro.
        return ReadKeys(command.Source).Contains(command.Key, StringComparer.OrdinalIgnoreCase)
            ? Mark(command.Source, command.Key, command.IsEnabled)
            : StartupExit.NotFound;
    }

    /// <inheritdoc />
    public IReadOnlyList<StartupEntry> Read() =>
    [
        .. ReadRun(StartupSource.UserRun), .. ReadRun(StartupSource.MachineRun), .. ReadRun(StartupSource.MachineRun32),
        .. ReadFolder(StartupSource.UserFolder), .. ReadFolder(StartupSource.MachineFolder), .. StoreStartup.Read(user),
        .. tasks?.Read() ?? [],
    ];

    /// <inheritdoc />
    public StartupExit Set(StartupEntry entry, bool isEnabled)
    {
        if (entry.IsLocked) return StartupExit.Refused;
        if (entry.Source == StartupSource.Task && SetTask(entry.Key, isEnabled) is { } exit) return exit;
        if (entry.NeedsAdministrator || entry.Source == StartupSource.Task)
            return StartupCommand.Create(entry.Source, entry.Key, isEnabled) is { } command ? elevate(command) : StartupExit.Refused;

        try
        {
            return entry.Source == StartupSource.StoreApp ? StoreStartup.Set(user, entry.Key, isEnabled) : Mark(entry.Source, entry.Key, isEnabled);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException or IOException)
        {
            return StartupExit.Refused;
        }
    }

    /// <summary>Cambia una tarea con los permisos que haya. <c>null</c> si no bastan.</summary>
    private StartupExit? SetTask(string path, bool isEnabled)
    {
        try
        {
            return tasks?.Set(path, isEnabled) ?? StartupExit.NotFound;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static (string Run, string Marks) PathsOf(StartupSource source) => source switch
    {
        StartupSource.MachineRun32 => ($@"Software\WOW6432Node\{Windows}\Run", $@"{Approved}\Run32"),
        StartupSource.UserFolder or StartupSource.MachineFolder => ("", $@"{Approved}\StartupFolder"),
        _ => (UserRun, UserMarks),
    };

    private RegistryKey RootOf(StartupSource source) => StartupCommand.IsForEveryone(source) ? machine : user;

    private string FolderOf(StartupSource source) => source == StartupSource.MachineFolder ? machineFolder : userFolder;

    private IReadOnlyList<string> ReadKeys(StartupSource source)
    {
        if (source is StartupSource.UserFolder or StartupSource.MachineFolder) return [.. Files(FolderOf(source)).Select(f => f.Name)];

        using RegistryKey? run = RootOf(source).OpenSubKey(PathsOf(source).Run);
        return [.. (run?.GetValueNames() ?? []).Where(n => n.Length > 0)];
    }

    private List<StartupEntry> ReadRun(StartupSource source)
    {
        var entries = new List<StartupEntry>();
        (string path, string marksPath) = PathsOf(source);
        using RegistryKey? run = RootOf(source).OpenSubKey(path);
        using RegistryKey? marks = RootOf(source).OpenSubKey(marksPath);
        foreach (string name in run?.GetValueNames() ?? [])
        {
            if (name.Length == 0 || run!.GetValue(name) is not string command || command.Trim().Length == 0) continue;

            string executable = CommandLine.ExecutableOf(Environment.ExpandEnvironmentVariables(command), File.Exists);
            (string title, string publisher) = Describe(executable);
            entries.Add(new StartupEntry(source, name, title.Length > 0 ? title : name, publisher, executable, IsEnabled(marks, name))
            {
                // Sin una ruta entera, Windows lo busca por su cuenta: no se puede decir que falte.
                IsMissing = Path.IsPathFullyQualified(executable) && !File.Exists(executable),
            });
        }

        return entries;
    }

    private List<StartupEntry> ReadFolder(StartupSource source)
    {
        using RegistryKey? marks = RootOf(source).OpenSubKey(PathsOf(source).Marks);
        return
        [
            .. Files(FolderOf(source)).Select(f => new StartupEntry(
                source, f.Name, Path.GetFileNameWithoutExtension(f.Name), "", f.FullName, IsEnabled(marks, f.Name))),
        ];
    }

    private static IEnumerable<FileInfo> Files(string folder) => Directory.Exists(folder)
        ? new DirectoryInfo(folder).EnumerateFiles().Where(f => !f.Name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase))
        : [];

    /// <summary>
    /// La marca del Administrador de tareas: doce bytes, y el primero dice si está desactivado cuando es impar. Sin marca,
    /// está activado.
    /// </summary>
    internal static bool IsEnabled(RegistryKey? marks, string name) => marks?.GetValue(name) is not byte[] { Length: > 0 } mark || (mark[0] & 1) == 0;

    private StartupExit Mark(StartupSource source, string key, bool isEnabled)
    {
        byte[] mark = new byte[12];
        mark[0] = (byte)(isEnabled ? 2 : 3);

        // Los últimos ocho son cuándo se desactivó.
        if (!isEnabled) BitConverter.TryWriteBytes(mark.AsSpan(4), DateTime.UtcNow.ToFileTimeUtc());
        using RegistryKey marks = RootOf(source).CreateSubKey(PathsOf(source).Marks);
        marks.SetValue(key, mark, RegistryValueKind.Binary);
        return StartupExit.Done;
    }

    /// <summary>Si un archivo está dentro de una carpeta.</summary>
    internal static bool IsInside(string path, string folder) => path.StartsWith(folder.TrimEnd('\\') + '\\', StringComparison.OrdinalIgnoreCase);

    internal static (string Title, string Publisher) Describe(string executable)
    {
        try
        {
            var version = FileVersionInfo.GetVersionInfo(executable);
            return (Real(version.FileDescription), Real(version.CompanyName));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return ("", "");
        }

        // Visual Studio pone «TODO: <descripción>» en los proyectos nuevos, y hay quien lo publica así.
        static string Real(string? text) => text?.Trim() is { } real && !real.StartsWith("TODO:", StringComparison.Ordinal) ? real : "";
    }
}
