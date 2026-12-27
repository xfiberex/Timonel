using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Processes;
using Timonel.Core.Services;
using Timonel.Core.Text;

namespace Timonel.Core.ViewModels;

/// <summary>Anchos de las columnas que se quitan en una ventana estrecha: primero la memoria y después el arranque.</summary>
public sealed partial class ServiceColumns : ObservableObject
{
    [ObservableProperty]
    public partial double Start { get; private set; } = 170;

    [ObservableProperty]
    public partial double Memory { get; private set; } = 88;

    /// <summary>Ajusta las columnas al ancho disponible para la lista.</summary>
    public void Fit(double width)
    {
        Memory = width < 760 ? 0 : 88;
        Start = width < 640 ? 0 : 170;
    }
}

/// <summary>Una fila de la lista de servicios.</summary>
public sealed partial class ServiceRow(string name, ServiceColumns columns) : ObservableObject
{
    public ServiceColumns Columns { get; } = columns;

    /// <summary>El nombre interno, que lo identifica.</summary>
    public string Name { get; } = name;

    public string DisplayName { get; private set; } = "";

    public StartMode StartMode { get; private set; }

    [ObservableProperty]
    public partial ServiceState State { get; private set; }

    [ObservableProperty]
    public partial string StateText { get; private set; } = "";

    [ObservableProperty]
    public partial string StartText { get; private set; } = "";

    [ObservableProperty]
    public partial string PortText { get; private set; } = "";

    [ObservableProperty]
    public partial string MemoryText { get; private set; } = "";

    internal void Update(ServiceSnapshot service, CultureInfo culture)
    {
        DisplayName = service.Entry.DisplayName;
        StartMode = service.StartMode;
        State = service.Entry.State;
        StateText = State switch
        {
            ServiceState.Running => "En marcha",
            ServiceState.Stopped => "Detenido",
            _ => "Cambiando",
        };
        StartText = ServiceMessages.NameOf(StartMode);
        PortText = string.Join(", ", service.Ports);
        MemoryText = service.MemoryBytes is { } memory ? Format.Bytes(memory, culture) : "";
    }

    /// <summary>La fila leída de corrido: es lo que dice el lector de pantalla.</summary>
    public override string ToString()
    {
        string port = PortText.Length > 0 ? $", puerto {PortText}" : "";
        string memory = MemoryText.Length > 0 ? $", memoria {MemoryText}" : "";
        return $"{DisplayName}, {StateText}, arranque {StartText}{port}{memory}";
    }
}

/// <summary>Estado de la página Servicios.</summary>
public sealed partial class ServicesViewModel(
    IServiceReader reader, ServiceManager manager, ProcessMonitor monitor, CultureInfo culture) : ObservableObject
{
    private bool _isReading;

    /// <summary>Por motor y por nombre. El orden no depende del estado: detener uno no lo cambia de sitio.</summary>
    public ObservableCollection<ServiceRow> Rows { get; } = [];

    public ServiceColumns Columns { get; } = new();

    [ObservableProperty]
    public partial bool HasError { get; private set; }

    /// <summary>Si ya se leyó y no hay ninguno.</summary>
    [ObservableProperty]
    public partial bool IsEmpty { get; private set; }

    /// <summary>Qué se está haciendo; vacío si nada.</summary>
    [ObservableProperty]
    public partial string Working { get; private set; } = "";

    /// <summary>Los cambios de arranque que se pueden deshacer.</summary>
    public IReadOnlyList<ServiceChange> Changes => manager.Changes;

    /// <summary>Lee los servicios. Si la lectura anterior sigue en marcha, no hace nada.</summary>
    public async Task RefreshAsync()
    {
        if (_isReading) return;

        _isReading = true;
        try
        {
            await monitor.RefreshAsync();
            IReadOnlyList<ProcessSnapshot> processes = [.. monitor.Processes.Select(p => p.Snapshot)];
            IReadOnlyList<ServiceSnapshot> services = await Task.Run(() => ServiceSnapshot.From(reader.ReadAll(), reader.ReadStartMode, processes));
            Show(services);
            HasError = false;
        }
        catch (Win32Exception)
        {
            HasError = true;
        }
        finally
        {
            _isReading = false;
        }
    }

    /// <summary>Los que están en marcha y dependen de un servicio.</summary>
    public Task<IReadOnlyList<string>> GetDependentsAsync(ServiceRow row) => Task.Run(() => reader.ReadRunningDependents(row.Name));

    /// <summary>Arranca, detiene o reinicia un servicio.</summary>
    public Task<ServiceReport> ControlAsync(ServiceRow row, ServiceVerb verb) => RunAsync(
        verb switch
        {
            ServiceVerb.Start => $"Arrancando {row.DisplayName}…",
            ServiceVerb.Stop => $"Deteniendo {row.DisplayName}…",
            _ => $"Reiniciando {row.DisplayName}…",
        },
        () => manager.Control(verb, row.Name));

    /// <summary>Cambia cuándo arranca un servicio.</summary>
    public Task<ServiceReport> SetStartModeAsync(string name, string displayName, StartMode mode) =>
        RunAsync($"Cambiando el arranque de {displayName}…", () => manager.SetStartMode(name, displayName, mode));

    private async Task<ServiceReport> RunAsync(string working, Func<ServiceReport> action)
    {
        // Windows solo puede preguntar una cosa a la vez.
        if (Working.Length > 0) return new ServiceReport(ServiceOutcome.Cancelled, []);

        Working = working;
        try
        {
            return await Task.Run(action);
        }
        catch (Win32Exception)
        {
            return new ServiceReport(ServiceOutcome.Refused, []);
        }
        finally
        {
            Working = "";
            await RefreshAsync();
        }
    }

    private void Show(IReadOnlyList<ServiceSnapshot> services)
    {
        // Instalar o quitar un servicio es raro: entonces se rehace la lista, y el resto de las veces solo se actualiza.
        if (!Rows.Select(r => r.Name).SequenceEqual(services.Select(s => s.Entry.Name)))
        {
            Rows.Clear();
            foreach (ServiceSnapshot service in services)
            {
                var row = new ServiceRow(service.Entry.Name, Columns);
                row.Update(service, culture);
                Rows.Add(row);
            }
        }

        for (int i = 0; i < services.Count; i++) Rows[i].Update(services[i], culture);
        IsEmpty = services.Count == 0;
    }
}
