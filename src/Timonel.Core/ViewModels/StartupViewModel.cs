using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Processes;
using Timonel.Core.Startup;
using Timonel.Core.Text;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.ViewModels;

/// <summary>Un programa que se abre con Windows, o que se abriría.</summary>
public sealed partial class StartupRow(StartupEntry entry, string memoryText, StartupColumns columns) : ObservableObject
{
    public StartupColumns Columns { get; } = columns;

    public StartupEntry Entry { get; private set; } = entry;

    public string Name => Entry.Name;

    /// <summary>El ejecutable, para su icono. Sin él no hay nada que leer.</summary>
    public string IconPath => Entry.IsMissing ? "" : Entry.Path;

    /// <summary>Quién lo hace y de dónde sale.</summary>
    public string Detail
    {
        get
        {
            string origin = Entry.Source switch
            {
                StartupSource.StoreApp => "Microsoft Store",
                StartupSource.UserFolder => T("Carpeta Inicio", "Startup folder"),
                StartupSource.MachineFolder => T("Carpeta Inicio, para todos los usuarios", "Startup folder, for all users"),
                StartupSource.Task => DescribeTask(),
                _ => Entry.NeedsAdministrator ? T("Para todos los usuarios", "For all users") : "",
            };
            return string.Join(" · ", new[] { Entry.IsMissing ? T("El archivo ya no existe", "The file no longer exists") : Entry.Publisher, origin }.Where(t => t.Length > 0));
        }
    }

    /// <summary>Lo que hay que saber antes de desactivarlo; vacío si únicamente deja de abrirse con Windows.</summary>
    public string DisableWarning => Entry.RunsAtOtherTimes
        ? T(
            "Es una tarea programada que se ejecuta también en otros momentos, y dejará de hacerlo en todos. El programa sigue instalado, y puedes volver a activarla.",
            "It’s a scheduled task that also runs at other times, and it will stop running at all of them. The program stays installed, and you can enable the task again.")
        : "";

    [ObservableProperty]
    public partial bool IsEnabled { get; private set; } = entry.IsEnabled;

    [ObservableProperty]
    public partial string StateText { get; private set; } = Describe(entry);

    /// <summary>Lo que ocupa ahora mismo; vacío si no está abierto.</summary>
    public string MemoryText { get; } = memoryText;

    /// <summary>La fila leída de corrido: es lo que dice el lector de pantalla.</summary>
    public override string ToString()
    {
        string detail = Detail.Length > 0 ? $", {Detail}" : "";
        string memory = MemoryText.Length > 0 ? T($", abierto ahora, memoria {MemoryText}", $", open now, memory {MemoryText}") : "";
        return $"{Name}, {StateText}{detail}{memory}";
    }

    internal void Update(StartupEntry entry)
    {
        Entry = entry;
        IsEnabled = entry.IsEnabled;
        StateText = Describe(entry);
    }

    /// <summary>Con el nombre de la tarea, que es como se busca en el Programador, salvo que ya sea el de la fila.</summary>
    private string DescribeTask()
    {
        string kind = Entry.RunsAtOtherTimes
            ? T("Tarea programada, también en otros momentos", "Scheduled task, also at other times")
            : T("Tarea programada", "Scheduled task");

        // Algunas acaban en el identificador de la cuenta, que no dice nada y el lector de pantalla leería entero.
        string name = AccountId().Replace(Entry.TaskName, "");
        return Entry.TaskName == Entry.Name || name.Length == 0 ? kind : $"{kind}: {name}";
    }

    [GeneratedRegex(@"[-_ ]*S-1-5-21(-\d+)+$")]
    private static partial Regex AccountId();

    private static string Describe(StartupEntry entry) => entry.IsEnabled ? T("Activado", "Enabled") : T("Desactivado", "Disabled");
}

/// <summary>Estado de la página Arranque.</summary>
public sealed partial class StartupViewModel(IStartupList list, ProcessMonitor monitor, CultureInfo culture) : ObservableObject
{
    public StartupColumns Columns { get; } = new();

    /// <summary>Primero lo que se abre, y por nombre. Al cambiar uno se queda en su sitio hasta la próxima visita.</summary>
    public ObservableCollection<StartupRow> Rows { get; } = [];

    [ObservableProperty]
    public partial string Summary { get; private set; } = "";

    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>Si ya se leyó y no hay nada.</summary>
    [ObservableProperty]
    public partial bool IsEmpty { get; private set; }

    /// <summary>Si hay un cambio a medias: Windows solo puede preguntar una cosa a la vez.</summary>
    [ObservableProperty]
    public partial bool IsWorking { get; private set; }

    /// <summary>Lee la lista.</summary>
    public async Task LoadAsync()
    {
        if (IsLoading || IsWorking) return;

        IsLoading = true;
        try
        {
            await monitor.RefreshAsync();
            ProcessSnapshot[] running = [.. monitor.Processes.Select(p => p.Snapshot)];
            IReadOnlyList<StartupEntry> entries = await Task.Run(list.Read);
            Rows.Clear();
            foreach (StartupEntry entry in entries.OrderByDescending(e => e.IsEnabled).ThenBy(e => e.Name, StringComparer.Create(culture, ignoreCase: true)))
            {
                ulong memory = 0;
                foreach (ProcessSnapshot process in running.Where(p => entry.Owns(p.Path))) memory += process.MemoryBytes;
                Rows.Add(new StartupRow(entry, memory > 0 ? Format.Bytes(memory, culture) : "", Columns));
            }

            Count();
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>Activa o desactiva un programa y devuelve qué contar.</summary>
    /// <returns>El texto, y si salió bien.</returns>
    public async Task<(string Message, bool IsFine)> SetAsync(StartupRow row, bool isEnabled)
    {
        if (IsWorking) return ("", true);

        IsWorking = true;
        try
        {
            (StartupExit exit, StartupEntry? now) = await Task.Run(() =>
            {
                StartupExit result = list.Set(row.Entry, isEnabled);

                // Se vuelve a leer: lo que cuenta es cómo quedó, no lo que se pidió.
                return (result, list.Read().FirstOrDefault(e => e.Source == row.Entry.Source && e.Key == row.Entry.Key));
            });
            if (now is not null) row.Update(now);
            Count();
            if (exit == StartupExit.Done && now?.IsEnabled != isEnabled) exit = StartupExit.Refused;
            return exit switch
            {
                StartupExit.Done when row.Entry.IsMissing => (isEnabled
                    ? T("Está activado, pero no se abrirá: su archivo ya no existe.", "It’s enabled, but it won’t open: its file no longer exists.")
                    : T("Windows ya no intentará abrirlo. Su archivo ya no existe.", "Windows won’t try to open it anymore. Its file no longer exists."), true),
                StartupExit.Done => (isEnabled
                    ? T("Se abrirá la próxima vez que inicies sesión.", "It will open the next time you sign in.")
                    : row.Entry.RunsAtOtherTimes ? T(
                        "Ya no se abrirá con Windows ni en los demás momentos que tenía programados. Sigue instalado, y puedes volver a activarlo.",
                        "It won’t open with Windows anymore, or at the other times it was scheduled for. It’s still installed, and you can enable it again.")
                    : T(
                        "Ya no se abrirá con Windows. Sigue instalado, y puedes abrirlo cuando quieras.",
                        "It won’t open with Windows anymore. It’s still installed, and you can open it whenever you like."), true),
                StartupExit.Cancelled => (T("No diste permiso, así que no ha cambiado nada.", "You didn’t give permission, so nothing has changed."), true),
                StartupExit.NotFound => (T("Ya no está en la lista: puede que lo hayas desinstalado.", "It’s no longer in the list: you may have uninstalled it."), false),
                _ => (Refused(row), false),
            };
        }
        catch (Win32Exception)
        {
            return (Refused(row), false);
        }
        finally
        {
            IsWorking = false;
        }
    }

    /// <summary>Dónde probar a mano: las tareas no salen en el Administrador de tareas.</summary>
    private static string Refused(StartupRow row) => row.Entry.Source == StartupSource.Task
        ? T("Windows no dejó cambiarlo. Prueba en el Programador de tareas de Windows.", "Windows didn’t allow the change. Try the Windows Task Scheduler.")
        : T("Windows no dejó cambiarlo. Prueba en el Administrador de tareas, que tiene la misma lista.", "Windows didn’t allow the change. Try Task Manager, which has the same list.");

    private void Count()
    {
        int enabled = Rows.Count(r => r.IsEnabled);
        IsEmpty = Rows.Count == 0;
        Summary = IsEmpty ? ""
            : (enabled switch
            {
                0 => T("Ningún programa se abre con Windows", "No programs open with Windows"),
                1 => T("1 programa se abre con Windows", "1 program opens with Windows"),
                _ => T($"{enabled} programas se abren con Windows", $"{enabled} programs open with Windows"),
            }) + (Rows.Count - enabled) switch
            {
                0 => "",
                1 => T(" y 1 está desactivado", ", and 1 is disabled"),
                int off => T($" y {off} están desactivados", $", and {off} are disabled"),
            };
    }
}
