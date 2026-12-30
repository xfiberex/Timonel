using FlaUI.Core.Definitions;
using Timonel.Core.Navigation;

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

        // En una máquina virtual puede no haber tarjeta gráfica, y entonces no se enseña.
        if (_session.Window.FindFirstDescendant(cf => cf.ByAutomationId("ChartGpu")) is not { } gpu) return;
        Assert.StartsWith("Gráfica de GPU, últimos dos minutos: ", gpu.Name);
        AppSession.Until(() => _session.Find("GpuNow").Name.EndsWith('%'), "La GPU sigue sin valor.");
    }
}
