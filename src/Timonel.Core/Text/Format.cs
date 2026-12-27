using System.Globalization;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.Text;

/// <summary>Cantidades escritas para leerse, con las mismas unidades que el Administrador de tareas.</summary>
public static class Format
{
    private static readonly string[] _units = ["B", "KB", "MB", "GB", "TB", "PB"];

    /// <summary>En español va separado del número, y en inglés no.</summary>
    public static string PercentSign => T(" %", "%");

    /// <summary>Tamaño con base 1024 y, a partir de MB, un decimal: <c>7,2 GB</c>.</summary>
    public static string Bytes(ulong bytes, CultureInfo culture)
    {
        double value = bytes;
        int unit = 0;
        while (value >= 1024 && unit < _units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return value.ToString(unit < 2 ? "N0" : "N1", culture) + " " + _units[unit];
    }

    /// <summary>Velocidad: <c>1,5 MB/s</c>.</summary>
    public static string Rate(double bytesPerSecond, CultureInfo culture) =>
        Bytes((ulong)Math.Max(0, bytesPerSecond), culture) + "/s";

    /// <summary>Porcentaje sin decimales: <c>81 %</c>, o <c>81%</c> en inglés.</summary>
    public static string Percent(double percent, CultureInfo culture) =>
        Math.Clamp(percent, 0, 100).ToString("N0", culture) + PercentSign;

    /// <summary>Porcentaje con un decimal, para cifras que casi siempre son pequeñas: <c>0,4 %</c>.</summary>
    public static string FinePercent(double percent, CultureInfo culture) =>
        Math.Clamp(percent, 0, 100).ToString("N1", culture) + PercentSign;

    /// <summary>Duración con sus dos unidades mayores: <c>3 d 4 h</c>, <c>2 h 15 min</c>, <c>8 min</c>.</summary>
    public static string Duration(TimeSpan time) => time switch
    {
        { TotalDays: >= 1 } => $"{(int)time.TotalDays} d {time.Hours} h",
        { TotalHours: >= 1 } => $"{time.Hours} h {time.Minutes} min",
        _ => $"{Math.Max(0, time.Minutes)} min",
    };
}
