using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Processes;
using Timonel.Core.Services;
using Timonel.Core.Text;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.ViewModels;

/// <summary>Anchos de las columnas que se quitan en una ventana estrecha: primero la memoria y después el arranque.</summary>
public sealed partial class ServiceColumns : ObservableObject, IScaledColumns
{
    private double _width = 800;

    /// <inheritdoc />
    public double Scale
    {
        get;
        set
        {
            field = value;
            Update();
        }
    } = 1;

    [ObservableProperty]
    public partial double State { get; private set; } = 104;

    [ObservableProperty]
    public partial double Port { get; private set; } = 88;

    [ObservableProperty]
    public partial double Start { get; private set; } = 170;

    [ObservableProperty]
    public partial double Memory { get; private set; } = 88;

    /// <summary>Ajusta las columnas al ancho disponible para la lista.</summary>
    public void Fit(double width)
    {
        _width = width;
        Update();
    }

    private void Update()
    {
        double width = _width / Scale;
        State = Scale * 104;
        Port = Scale * 88;
        Memory = Scale * (width < 760 ? 0 : 88);
        Start = Scale * (width < 640 ? 0 : 170);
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

    /// <summary>Si Windows depende de él y no se toca.</summary>
    public bool IsEssential { get; } = ServiceRules.IsEssential(name);

    /// <summary>Si es de desarrollo.</summary>
    public bool IsDevelopment { get; } = DevServices.Classify(name) is not null;

    /// <summary>Si se puede cambiar cuándo arranca.</summary>
    public bool CanChangeStart => !IsEssential && StartMode != StartMode.Unknown && !ServiceRules.IsPerSession(Name);

    /// <summary>El nombre interno y, si no se puede tocar, por qué.</summary>
    public string Detail => IsEssential ? $"{Name} · {T("Windows depende de él", "Windows depends on it")}" : Name;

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
            ServiceState.Running => T("En marcha", "Running"),
            ServiceState.Stopped => T("Detenido", "Stopped"),
            _ => T("Cambiando", "Changing"),
        };
        StartText = ServiceMessages.NameOf(StartMode);
        PortText = string.Join(", ", service.Ports);
        MemoryText = service.MemoryBytes is { } memory ? Format.Bytes(memory, culture) : "";
    }

    /// <summary>La fila leída de corrido: es lo que dice el lector de pantalla.</summary>
    public override string ToString()
    {
        string port = PortText.Length == 0 ? ""
            : PortText.Contains(',') ? $", {T("puertos", "ports")} {PortText}"
            : $", {T("puerto", "port")} {PortText}";
        string memory = MemoryText.Length > 0 ? $", {T("memoria", "memory")} {MemoryText}" : "";
        string essential = IsEssential ? T(", Windows depende de él", ", Windows depends on it") : "";
        return $"{DisplayName}, {StateText}, {T("tipo de inicio", "startup type")} {StartText}{port}{memory}{essential}";
    }
}

/// <summary>Estado de la página Servicios.</summary>
public sealed partial class ServicesViewModel(
    IServiceReader reader, ServiceManager manager, ProcessMonitor monitor, CultureInfo culture) : ObservableObject
{
    /// <summary>
    /// Cuándo arranca cada uno. Preguntarlo de trescientos servicios cada dos segundos sería caro, y casi nunca cambia: se
    /// olvida al entrar en la página y después de cada cambio.
    /// </summary>
    private readonly ConcurrentDictionary<string, StartMode> _startModes = new();

    /// <summary>La fila de cada servicio, también la de los que la búsqueda esconde.</summary>
    private readonly Dictionary<string, ServiceRow> _rows = [];

    private IReadOnlyList<ServiceSnapshot> _services = [];
    private bool _isReading;

    /// <summary>Por motor y por nombre. El orden no depende del estado: detener uno no lo cambia de sitio.</summary>
    public ObservableCollection<ServiceRow> Rows { get; } = [];

    public ServiceColumns Columns { get; } = new();

    [ObservableProperty]
    public partial bool HasError { get; private set; }

    /// <summary>Si la lista está vacía porque todavía se está leyendo.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; } = true;

    /// <summary>Si se enseñan todos los de Windows, y no solo los de desarrollo.</summary>
    [ObservableProperty]
    public partial bool IsAll { get; private set; }

    [ObservableProperty]
    public partial string Search { get; set; } = "";

    /// <summary>Qué decir cuando no hay filas; vacío si las hay o si todavía no se ha leído nada.</summary>
    [ObservableProperty]
    public partial string EmptyText { get; private set; } = "";

    /// <summary>Qué se está haciendo; vacío si nada.</summary>
    [ObservableProperty]
    public partial string Working { get; private set; } = "";

    /// <summary>Los cambios de arranque que se pueden deshacer, según la última lectura de Windows.</summary>
    public IReadOnlyList<ServiceChange> Changes { get; private set; } = [];

    /// <summary>Cambia entre los de desarrollo y todos.</summary>
    public Task ShowAsync(bool all)
    {
        if (IsAll == all) return Task.CompletedTask;

        IsAll = all;
        _services = [];
        Rows.Clear();
        EmptyText = "";
        IsLoading = true;
        return RefreshAsync();
    }

    /// <summary>Olvida cuándo arranca cada uno: pudo cambiar desde fuera.</summary>
    public void Forget() => _startModes.Clear();

    partial void OnSearchChanged(string value) => Show();

    /// <summary>Lee los servicios. Si la lectura anterior sigue en marcha, no hace nada.</summary>
    public async Task RefreshAsync()
    {
        if (_isReading) return;

        _isReading = true;
        bool all = IsAll;
        try
        {
            await monitor.RefreshAsync();
            IReadOnlyList<ProcessSnapshot> processes = [.. monitor.Processes.Select(p => p.Snapshot)];
            StartMode StartModeOf(string name) => _startModes.GetOrAdd(name, reader.ReadStartMode);
            (IReadOnlyList<ServiceSnapshot> services, IReadOnlyList<ServiceChange> changes) = await Task.Run(() =>
            {
                IReadOnlyList<ServiceEntry> entries = reader.ReadAll();
                IReadOnlyList<ServiceSnapshot> snapshots = all
                    ? ServiceSnapshot.All(entries, StartModeOf, processes)
                    : ServiceSnapshot.From(entries, StartModeOf, processes);
                return (snapshots, manager.Undoable(entries));
            });
            Changes = changes;

            if (all == IsAll)
            {
                _services = services;
                foreach (string gone in _rows.Keys.Except(services.Select(s => s.Entry.Name)).ToList()) _rows.Remove(gone);
                Show();
                IsLoading = false;
            }

            HasError = false;
        }
        catch (Win32Exception)
        {
            HasError = true;
            if (all == IsAll) IsLoading = false;
        }
        finally
        {
            _isReading = false;
        }

        // Se cambió de vista mientras se leía: esa lectura ya no era la que tocaba.
        if (all != IsAll) await RefreshAsync();
    }

    /// <summary>Vuelve a leer lo que se puede deshacer, para enseñarlo como está Windows en este momento.</summary>
    public async Task<IReadOnlyList<ServiceChange>> ReadChangesAsync()
    {
        try
        {
            Changes = await Task.Run(() => manager.Undoable(reader.ReadAll()));
        }
        catch (Win32Exception)
        {
            // Sin poder comprobarlo, no se ofrece nada.
            Changes = [];
            HasError = true;
        }

        return Changes;
    }

    /// <summary>Los que están en marcha y dependen de un servicio.</summary>
    public Task<IReadOnlyList<string>> GetDependentsAsync(ServiceRow row) => Task.Run(() => reader.ReadRunningDependents(row.Name));

    /// <summary>Arranca, detiene o reinicia un servicio.</summary>
    public Task<ServiceReport> ControlAsync(ServiceRow row, ServiceVerb verb) => RunAsync(
        verb switch
        {
            ServiceVerb.Start => T($"Arrancando {row.DisplayName}…", $"Starting {row.DisplayName}…"),
            ServiceVerb.Stop => T($"Deteniendo {row.DisplayName}…", $"Stopping {row.DisplayName}…"),
            _ => T($"Reiniciando {row.DisplayName}…", $"Restarting {row.DisplayName}…"),
        },
        () => manager.Control(verb, row.Name));

    /// <summary>Cambia cuándo arranca un servicio.</summary>
    public Task<ServiceReport> SetStartModeAsync(string name, string displayName, StartMode mode) =>
        RunAsync(T($"Cambiando el tipo de inicio de {displayName}…", $"Changing the startup type of {displayName}…"), () => manager.SetStartMode(name, displayName, mode));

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
            Forget();
            await RefreshAsync();
        }
    }

    private void Show()
    {
        string search = Search.Trim();
        IReadOnlyList<ServiceSnapshot> services = search.Length == 0 ? _services :
        [
            .. _services.Where(s => s.Entry.DisplayName.Contains(search, StringComparison.CurrentCultureIgnoreCase)
                || s.Entry.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || s.Ports.Any(p => p.ToString(CultureInfo.InvariantCulture) == search)),
        ];

        Rows.Show([.. services.Select(RowOf)]);
        EmptyText = services.Count > 0 ? ""
            : search.Length == 0 ? T("No hay ningún servicio de desarrollo instalado.", "No development services are installed.")
            : IsAll ? T($"Ningún servicio coincide con «{search}».", $"No service matches “{search}”.")
            : T($"Ningún servicio de desarrollo coincide con «{search}». Prueba en Todos.", $"No development service matches “{search}”. Try All.");
    }

    /// <summary>Su fila, puesta al día: la misma mientras siga instalado.</summary>
    private ServiceRow RowOf(ServiceSnapshot service)
    {
        if (!_rows.TryGetValue(service.Entry.Name, out ServiceRow? row)) _rows[service.Entry.Name] = row = new ServiceRow(service.Entry.Name, Columns);
        row.Update(service, culture);
        return row;
    }
}
