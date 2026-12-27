namespace Timonel.Core.Programs;

/// <summary>
/// Las tablas que escribe winget. Se cortan por la posición de cada columna y nunca por el texto de la cabecera, que
/// winget traduce al idioma de Windows.
/// </summary>
public static class WingetTable
{
    /// <summary>Una fila ya cortada, y la línea de la que salió.</summary>
    /// <param name="Table">En qué tabla está, desde 0: winget puede escribir varias seguidas.</param>
    /// <param name="Cells">Las celdas, sin espacios alrededor.</param>
    /// <param name="Line">La línea entera.</param>
    public readonly record struct Row(int Table, string[] Cells, string Line);

    /// <summary>Las filas de todas las tablas de la salida.</summary>
    public static IReadOnlyList<Row> Parse(string output)
    {
        // Un retorno suelto también acaba la línea: winget dibuja su progreso con ellos, delante de la cabecera.
        string[] lines = output.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var rows = new List<Row>();
        List<int>? columns = null;
        int table = -1;
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (IsSeparator(line) && i > 0)
            {
                columns = ColumnStarts(lines[i - 1]);
                table++;
            }
            else if (columns is { Count: >= 2 } && !string.IsNullOrWhiteSpace(line) && !(i + 1 < lines.Length && IsSeparator(lines[i + 1])))
            {
                rows.Add(new Row(table, Cut(line, columns), line));
            }
        }

        return rows;
    }

    private static bool IsSeparator(string line)
    {
        string trimmed = line.Trim();
        return trimmed.Length > 10 && trimmed.All(c => c == '-');
    }

    private static List<int> ColumnStarts(string header) =>
        [.. Enumerable.Range(0, header.Length).Where(i => !char.IsWhiteSpace(header[i]) && (i == 0 || char.IsWhiteSpace(header[i - 1])))];

    private static string[] Cut(string line, List<int> starts) =>
    [
        .. starts.Select((start, i) =>
        {
            int end = Math.Min(i + 1 < starts.Count ? starts[i + 1] : line.Length, line.Length);
            return start < end ? line[start..end].Trim() : "";
        }),
    ];
}
