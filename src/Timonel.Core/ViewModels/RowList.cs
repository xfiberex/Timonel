using System.Collections.ObjectModel;

namespace Timonel.Core.ViewModels;

/// <summary>Cambia lo que enseña una lista tocando solo la diferencia: lo que sigue conserva su sitio, su fila en pantalla y si está elegido.</summary>
internal static class RowList
{
    public static void Show<T>(this ObservableCollection<T> rows, IReadOnlyList<T> wanted)
        where T : class
    {
        HashSet<T> kept = [.. wanted];
        for (int i = rows.Count - 1; i >= 0; i--)
        {
            if (!kept.Contains(rows[i])) rows.RemoveAt(i);
        }

        for (int i = 0; i < wanted.Count; i++)
        {
            if (i < rows.Count && ReferenceEquals(rows[i], wanted[i])) continue;

            int old = rows.IndexOf(wanted[i]);
            if (old >= 0) rows.Move(old, i);
            else rows.Insert(i, wanted[i]);
        }
    }
}
