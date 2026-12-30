using System.Globalization;
using Timonel.Core.Connections;
using Timonel.Core.Monitoring;
using Timonel.Core.ViewModels;

namespace Timonel.Tests;

/// <summary>El texto grande de Windows y lo que un lector de pantalla dice de una gráfica.</summary>
public sealed class AccessibilityTests
{
    [Theory]
    [InlineData(new double[] { 10, 42, 1, 3 }, "ahora 3 %, media 14 %, máximo 42 %")]
    [InlineData(new double[] { 5 }, "ahora 5 %, media 5 %, máximo 5 %")]
    [InlineData(new double[0], "todavía sin datos")]
    public void Chart_IsToldInWords(double[] values, string expected) =>
        Assert.Equal(expected, ChartSummary.Describe([.. values.Select(v => (double?)v)], Percent));

    [Fact]
    public void Chart_WithGaps_CountsOnlyWhatIsKnown()
    {
        Assert.Equal("ahora sin dato, media 20 %, máximo 30 %", ChartSummary.Describe([null, 10, null, 30, null], Percent));
        Assert.Equal("todavía sin datos", ChartSummary.Describe([null, null], Percent));
        Assert.Equal("todavía sin datos", ChartSummary.Describe(null, Percent));
    }

    /// <summary>Al doble de tamaño, las columnas miden el doble y caben como en media ventana.</summary>
    [Fact]
    public void Columns_GrowWithTheText_AndDropWhatDoesNotFit()
    {
        var processes = new ProcessColumns();
        processes.Fit(1000);
        Assert.Equal((76, 96, 76, 96, 100), (processes.Id, processes.Port, processes.Cpu, processes.Memory, processes.Io));
        processes.Scale = 2;
        Assert.Equal((0, 160, 124, 172, 0), (processes.Id, processes.Port, processes.Cpu, processes.Memory, processes.Io));

        var services = new ServiceColumns();
        services.Fit(1000);
        services.Scale = 1.5;
        Assert.Equal((156, 255, 132, 0), (services.State, services.Start, services.Port, services.Memory));

        var startup = new StartupColumns { Scale = 2 };
        startup.Fit(1000);
        Assert.Equal((256, 208), (startup.State, startup.Memory));
        startup.Fit(700);
        Assert.Equal((256, 0), (startup.State, startup.Memory));

        var connections = new ConnectionColumns { Scale = 2 };
        connections.Fit(1000);
        Assert.Equal((144, 352, 0, 0), (connections.Port, connections.Place, connections.Direction, connections.State));
    }

    private static string Percent(double value) => $"{value.ToString("0", CultureInfo.InvariantCulture)} %";
}
