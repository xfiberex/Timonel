using static Timonel.Core.Text.Texts;

namespace Timonel.Core.Monitoring;

/// <summary>Lo que se ve de un vistazo en una gráfica, dicho con palabras.</summary>
public static class ChartSummary
{
    /// <param name="values">Los valores, del más antiguo al más reciente; <c>null</c> donde no se sabe.</param>
    /// <param name="format">Cómo se escribe un valor.</param>
    public static string Describe(IReadOnlyList<double?>? values, Func<double, string> format)
    {
        double[] known = [.. (values ?? []).OfType<double>()];
        if (known.Length == 0) return T("todavía sin datos", "no data yet");

        string now = values![^1] is { } last ? format(last) : T("sin dato", "no data");
        return T(
            $"ahora {now}, media {format(known.Average())}, máximo {format(known.Max())}",
            $"now {now}, average {format(known.Average())}, maximum {format(known.Max())}");
    }
}
