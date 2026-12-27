namespace Timonel.Core.Startup;

/// <summary>Saca el ejecutable de una orden del registro.</summary>
public static class CommandLine
{
    /// <summary>
    /// La ruta del ejecutable. Muchos programas escriben la suya con espacios y sin comillas; Windows prueba entonces a
    /// cortar en cada espacio hasta que encuentra un archivo, y aquí se hace lo mismo.
    /// </summary>
    /// <param name="command">La orden, con las variables de entorno ya resueltas.</param>
    /// <param name="exists">Si existe un archivo.</param>
    public static string ExecutableOf(string command, Func<string, bool> exists)
    {
        command = command.Trim();
        if (command.StartsWith('"'))
        {
            int end = command.IndexOf('"', 1);
            return end < 0 ? command[1..] : command[1..end];
        }

        for (int space = command.IndexOf(' '); space >= 0; space = command.IndexOf(' ', space + 1))
        {
            if (exists(command[..space])) return command[..space];
        }

        if (exists(command)) return command;

        // No está: se enseña hasta el .exe, para poder decir cuál falta.
        int extension = command.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        return extension < 0 ? command : command[..(extension + 4)];
    }
}
