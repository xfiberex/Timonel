using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Processes;
using Timonel.Core.Startup;
using Timonel.Core.Text;

namespace Timonel.Core.ViewModels;

/// <summary>Un programa que se abre con Windows, o que se abriría.</summary>
public sealed partial class StartupRow(StartupEntry entry, string memoryText) : ObservableObject
{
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
                StartupSource.UserFolder => "Carpeta Inicio",
                StartupSource.MachineFolder => "Carpeta Inicio, para todos los usuarios",
                _ => Entry.NeedsAdministrator ? "Para todos los usuarios" : "",
            };
            return string.Join(" · ", new[] { Entry.IsMissing ? "El archivo ya no existe" : Entry.Publisher, origin }.Where(t => t.Length > 0));
        }
    }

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
        string memory = MemoryText.Length > 0 ? $", abierto ahora, memoria {MemoryText}" : "";
        return $"{Name}, {StateText}{detail}{memory}";
    }

    internal void Update(StartupEntry entry)
    {
        Entry = entry;
        IsEnabled = entry.IsEnabled;
        StateText = Describe(entry);
    }

    private static string Describe(StartupEntry entry) => entry.IsEnabled ? "Activado" : "Desactivado";
}

/// <summary>Estado de la página Arranque.</summary>
public sealed partial class StartupViewModel(IStartupList list, ProcessMonitor monitor, CultureInfo culture) : ObservableObject
{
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
                Rows.Add(new StartupRow(entry, memory > 0 ? Format.Bytes(memory, culture) : ""));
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
                StartupExit.Done => (isEnabled
                    ? "Se abrirá la próxima vez que inicies sesión."
                    : "Ya no se abrirá con Windows. Sigue instalado, y puedes abrirlo cuando quieras.", true),
                StartupExit.Cancelled => ("No diste permiso, así que no ha cambiado nada.", true),
                StartupExit.NotFound => ("Ya no está en la lista: puede que lo hayas desinstalado.", false),
                _ => ("Windows no dejó cambiarlo.", false),
            };
        }
        catch (Win32Exception)
        {
            return ("Windows no dejó cambiarlo.", false);
        }
        finally
        {
            IsWorking = false;
        }
    }

    private void Count()
    {
        int enabled = Rows.Count(r => r.IsEnabled);
        IsEmpty = Rows.Count == 0;
        Summary = IsEmpty ? ""
            : (enabled switch
            {
                0 => "Ningún programa se abre con Windows",
                1 => "1 programa se abre con Windows",
                _ => $"{enabled} programas se abren con Windows",
            }) + (Rows.Count - enabled) switch
            {
                0 => "",
                1 => " y 1 está desactivado",
                int off => $" y {off} están desactivados",
            };
    }
}
