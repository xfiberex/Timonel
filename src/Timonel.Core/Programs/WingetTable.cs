namespace Timonel.Core.Programs;

/// <summary>
/// Las tablas que escribe winget. Se cortan por el puesto que ocupa cada columna en pantalla y nunca por el texto de la cabecera, que
/// winget traduce al idioma de Windows.
/// </summary>
public static class WingetTable
{
    /// <summary>Una fila ya cortada, y la línea de la que salió.</summary>
    /// <param name="Table">En qué tabla está, desde 0: winget puede escribir varias seguidas.</param>
    /// <param name="IsAnnounced">Si la tabla lleva delante una frase que la presenta, acabada en dos puntos.</param>
    /// <param name="Cells">Las celdas, sin espacios alrededor.</param>
    /// <param name="Line">La línea entera.</param>
    public readonly record struct Row(int Table, bool IsAnnounced, string[] Cells, string Line);

    /// <summary>Las filas de todas las tablas de la salida.</summary>
    public static IReadOnlyList<Row> Parse(string output)
    {
        // Un retorno suelto también acaba la línea: winget dibuja su progreso con ellos, delante de la cabecera.
        string[] lines = output.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var rows = new List<Row>();
        List<int>? columns = null;
        int table = -1;
        bool isAnnounced = false;
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (IsSeparator(line) && i > 0)
            {
                columns = ColumnStarts(lines[i - 1]);
                table++;

                // Solo con los dos puntos: delante de cualquier tabla puede ir un «Error al intentar actualizar el origen: winget».
                isAnnounced = i > 1 && lines[i - 2].TrimEnd() is [.., ':' or '：'];
            }
            else if (columns is { Count: >= 2 } && !string.IsNullOrWhiteSpace(line) && !(i + 1 < lines.Length && IsSeparator(lines[i + 1])))
            {
                rows.Add(new Row(table, isAnnounced, Cut(line, columns), line));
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
        [.. DisplayWidth.Columns(header).Where(c => c.Index < header.Length && !char.IsWhiteSpace(header[c.Index]) && (c.Index == 0 || char.IsWhiteSpace(header[c.Index - 1]))).Select(c => c.Column)];

    private static string[] Cut(string line, List<int> starts)
    {
        (int Index, int Column)[] columns = [.. DisplayWidth.Columns(line)];
        int[] cuts = [.. starts.Select(start => columns.FirstOrDefault(c => c.Column >= start, columns[^1]).Index), line.Length];
        return [.. starts.Select((_, i) => line[cuts[i]..cuts[i + 1]].Trim())];
    }
}
