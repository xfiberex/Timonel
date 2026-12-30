using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Connections;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.ViewModels;

/// <summary>Los anchos de las columnas de la página Conexiones, que cambian con el de la ventana.</summary>
public sealed partial class ConnectionColumns : ObservableObject, IScaledColumns
{
    /// <summary>Lo que gasta cada fila antes del nombre: los márgenes, el botón de desplegar, el icono y las separaciones.</summary>
    private const double Fixed = 92;

    /// <summary>El sitio que se le guarda al nombre: unas diez letras.</summary>
    private const double NameRoom = 80;

    /// <summary>Con menos no se lee nada, y es mejor dárselo al nombre.</summary>
    private const double LeastDetail = 60;

    private double _width = 790;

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

    private bool _isMeasuring;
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

    /// <summary>La de lo recibido y la de lo enviado por segundo.</summary>
    [ObservableProperty]
    public partial double Rate { get; private set; }

    [ObservableProperty]
    public partial double Total { get; private set; }

    /// <summary>Lo más que puede ocupar lo que va junto al nombre: la dirección, el PID o el equipo.</summary>
    [ObservableProperty]
    public partial double Detail { get; private set; } = 300;

    /// <summary>En una ventana estrecha se quedan las que contestan con quién y por dónde.</summary>
    public void Fit(double width)
    {
        _width = width;
        Update();
    }

    internal void Show(ConnectionView view, bool isMeasuring)
    {
        _view = view;
        _isMeasuring = isMeasuring && view == ConnectionView.Connections;
        Update();
    }

    private void Update()
    {
        // Al medir, el sentido y el estado dejan su sitio al consumo si no caben todos.
        double width = _width / Scale;
        bool hasRoom = width >= (_isMeasuring ? 1000 : 640);

        // Por debajo de esto, el nombre del programa no cabría. Al medir se queda el total, que es por lo que se ordena.
        bool isNarrow = width < (_view == ConnectionView.Connections && !_isMeasuring ? 500 : 590);
        Port = Scale * (_view == ConnectionView.RemoteDesktop ? 0 : isNarrow ? 60 : 72);
        Protocol = Scale * (_view == ConnectionView.Ports && !isNarrow ? 90 : 0);
        Place = Scale * (_view switch
        {
            ConnectionView.RemoteDesktop => isNarrow ? 136 : 220,
            ConnectionView.Ports => isNarrow ? 142 : 176,
            _ => isNarrow || (_isMeasuring && width < 640) ? 0 : hasRoom ? 176 : 120,
        });
        Direction = Scale * (_view == ConnectionView.Connections && hasRoom ? 90 : 0);
        State = Scale * (_view == ConnectionView.RemoteDesktop ? isNarrow ? 96 : 120 : _view == ConnectionView.Connections && hasRoom ? 120 : 0);
        Rate = Scale * (_isMeasuring && !isNarrow ? 90 : 0);
        Total = Scale * (_isMeasuring ? 84 : 0);

        double detail = _width - Fixed - (Scale * NameRoom) - Port - Protocol - Place - Direction - State - (2 * Rate) - Total;
        Detail = detail < Scale * LeastDetail ? 0 : Math.Min(detail, Scale * 300);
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
    public partial string ReceivedText { get; internal set; } = "";

    [ObservableProperty]
    public partial string SentText { get; internal set; } = "";

    [ObservableProperty]
    public partial string TotalText { get; internal set; } = "";

    [ObservableProperty]
    public partial bool CanExpand { get; internal set; }

    [ObservableProperty]
    public partial bool IsExpanded { get; internal set; }

    /// <summary>El programa del que cuelga, para decirlo: en pantalla solo se nota por el sangrado.</summary>
    public string ParentName { get; internal set; } = "";

    /// <summary>Lo que dice el lector de pantalla.</summary>
    public override string ToString() => string.Join(", ", new[]
    {
        Name + GroupText.Of(CanExpand, IsExpanded, ParentName), Detail, PortText.Length > 0 ? $"{T("puerto", "port")} {PortText}" : "", ProtocolText, PlaceText, DirectionText, StateText,
        TotalText.Length > 0 ? T($"recibe {ReceivedText}, envía {SentText}, {TotalText} en total", $"receiving {ReceivedText}, sending {SentText}, {TotalText} in total") : "",
    }.Where(t => t.Length > 0));
}
