using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Connections;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.ViewModels;

/// <summary>Los anchos de las columnas de la página Conexiones, que cambian con el de la ventana.</summary>
public sealed partial class ConnectionColumns : ObservableObject
{
    private bool _isNarrow;
    private ConnectionView _view;

    [ObservableProperty]
    public partial double Port { get; private set; } = 72;

    [ObservableProperty]
    public partial double Protocol { get; private set; } = 90;

    [ObservableProperty]
    public partial double Place { get; private set; } = 176;

    [ObservableProperty]
    public partial double Direction { get; private set; } = 90;

    [ObservableProperty]
    public partial double State { get; private set; } = 120;

    /// <summary>En una ventana estrecha se quedan las que contestan con quién y por dónde.</summary>
    public void Fit(double width)
    {
        _isNarrow = width < 640;
        Update();
    }

    internal void Show(ConnectionView view)
    {
        _view = view;
        Update();
    }

    private void Update()
    {
        Port = _view == ConnectionView.RemoteDesktop ? 0 : 72;
        Protocol = _view == ConnectionView.Ports ? 90 : 0;
        Place = _view == ConnectionView.RemoteDesktop ? 220 : 176;
        Direction = _view == ConnectionView.Connections && !_isNarrow ? 90 : 0;
        State = _view == ConnectionView.Ports || (_isNarrow && _view == ConnectionView.Connections) ? 0 : 120;
    }
}

/// <summary>Un programa, una de sus conexiones, un puerto abierto o una sesión remota. Es siempre la misma mientras exista.</summary>
/// <param name="key">Lo que la identifica entre lecturas.</param>
/// <param name="isChild">Si cuelga de un programa.</param>
/// <param name="columns">Los anchos, que comparten todas.</param>
public sealed partial class ConnectionRow(string key, bool isChild, ConnectionColumns columns) : ObservableObject
{
    public string Key { get; } = key;

    public bool IsChild { get; } = isChild;

    public ConnectionColumns Columns { get; } = columns;

    /// <summary>El ejecutable del que sacar el icono, o vacío.</summary>
    public string IconPath { get; internal init; } = "";

    /// <summary>Lo que se copia: la dirección del otro lado, o vacío si la fila es de varias.</summary>
    [ObservableProperty]
    public partial string Address { get; internal set; } = "";

    [ObservableProperty]
    public partial string Name { get; internal set; } = "";

    [ObservableProperty]
    public partial string Detail { get; internal set; } = "";

    [ObservableProperty]
    public partial string PortText { get; internal set; } = "";

    [ObservableProperty]
    public partial string ProtocolText { get; internal set; } = "";

    [ObservableProperty]
    public partial string PlaceText { get; internal set; } = "";

    [ObservableProperty]
    public partial string DirectionText { get; internal set; } = "";

    [ObservableProperty]
    public partial string StateText { get; internal set; } = "";

    [ObservableProperty]
    public partial bool CanExpand { get; internal set; }

    [ObservableProperty]
    public partial bool IsExpanded { get; internal set; }

    /// <summary>Lo que dice el lector de pantalla.</summary>
    public override string ToString() => string.Join(", ", new[]
    {
        Name, Detail, PortText.Length > 0 ? $"{T("puerto", "port")} {PortText}" : "", ProtocolText, PlaceText, DirectionText, StateText,
    }.Where(t => t.Length > 0));
}
