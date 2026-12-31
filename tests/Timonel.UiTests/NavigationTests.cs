using System.Drawing;
using FlaUI.Core.Definitions;
using Timonel.Core.Navigation;
using Timonel.Native;

namespace Timonel.UiTests;

public sealed class NavigationTests : IDisposable
{
    private readonly AppSession _session = new();

    public void Dispose() => _session.Dispose();

    [Fact]
    public void EverySection_OpensItsPage()
    {
        foreach (Section section in Sections.All.Skip(1).Append(Sections.Settings).Append(Sections.Home))
        {
            _session.Open(section.Id);
            AppSession.Until(() => _session.Find("PageTitle").Name == section.Title, $"La sección {section.Title} no se abrió.");
        }
    }

    /// <summary>Al cambiar de sección, el título y las pestañas no saltan de sitio. En una ventana ancha es donde más se notaba.</summary>
    [Theory]
    [InlineData(WindowVisualState.Normal, 740)]
    [InlineData(WindowVisualState.Normal, 500)]
    [InlineData(WindowVisualState.Maximized, 740)]
    public void Titles_AndTabs_StayInTheSamePlace(WindowVisualState state, double height)
    {
        _session.Resize(1100, height);
        _session.Window.Patterns.Window.Pattern.SetWindowVisualState(state);
        if (state == WindowVisualState.Maximized) AppSession.Until(() => _session.Window.Patterns.Window.Pattern.WindowVisualState.Value == state, "No se maximiza.");

        var titles = new Dictionary<string, Point>();
        foreach (Section section in Sections.All.Append(Sections.Settings))
        {
            _session.Open(section.Id);
            AppSession.Until(() => _session.Find("PageTitle").Name == section.Title, $"La sección {section.Title} no se abrió.");
            titles[section.Id] = _session.PlaceOf("PageTitle");
        }

        Assert.True(AreTogether(titles), $"Los títulos no coinciden: {Describe(titles)}.");

        var tabs = new Dictionary<string, Point>();
        foreach ((string section, string tab) in new[] { ("processes", "ViewAll"), ("connections", "ViewConnections"), ("programs", "TabUpdates"), ("cleanup", "TabTemporary"), ("services", "ServicesDevelopment") })
        {
            _session.Open(section);
            tabs[section] = _session.PlaceOf(tab);

            // Con poca altura van detrás del título, y empiezan donde él acaba.
            if (height < 620) tabs[section] = tabs[section] with { X = 0 };
        }

        Assert.True(AreTogether(tabs), $"Las pestañas no coinciden: {Describe(tabs)}.");

        // Un píxel es redondeo: con la pantalla al 125 %, las medidas no caen en píxeles enteros.
        static bool AreTogether(Dictionary<string, Point> places) =>
            places.Values.Max(p => p.X) - places.Values.Min(p => p.X) <= 1 && places.Values.Max(p => p.Y) - places.Values.Min(p => p.Y) <= 1;

        static string Describe(Dictionary<string, Point> places) => string.Join(", ", places.Select(p => $"{p.Key} {p.Value.X},{p.Value.Y}"));
    }

    [Fact]
    public void Home_ShowsRealReadings()
    {
        foreach (string id in new[] { "CpuText", "MemoryText", "DriveText" })
            AppSession.Until(() => _session.Find(id).Name.EndsWith('%'), $"{id} sigue sin valor.");
    }

    [Fact]
    public void Performance_HasFourNamedChartsWithValues()
    {
        _session.Open("performance");

        foreach (string id in new[] { "ChartCpu", "ChartMemory", "ChartDisk", "ChartNetwork" })
        {
            Assert.Equal(ControlType.Image, _session.Find(id).ControlType);
            Assert.StartsWith("Gráfica de", _session.Find(id).Name);
        }

        foreach (string id in new[] { "CpuNow", "MemoryNow", "DiskNow" })
            AppSession.Until(() => _session.Find(id).Name.EndsWith('%'), $"{id} sigue sin valor.");
    }

    public static bool HasGpu => new SystemReader().Read().Gpus.Count > 0;

    [FactWhen(typeof(NavigationTests), nameof(HasGpu), "Este equipo no tiene tarjeta gráfica, como pasa en una máquina virtual, y no se enseña.")]
    public void Performance_HasTheGpuChart()
    {
        _session.Open("performance");

        Assert.StartsWith("Gráfica de GPU, últimos dos minutos: ", _session.Find("ChartGpu").Name);
        AppSession.Until(() => _session.Find("GpuNow").Name.EndsWith('%'), "La GPU sigue sin valor.");
    }
}
