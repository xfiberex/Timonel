namespace Timonel.Core.Processes;

/// <summary>
/// Reduce la línea de comandos de un proceso de desarrollo a un nombre corto: <c>vite</c>, <c>-m uvicorn</c>,
/// <c>server.js</c>. Las reglas vienen de ProcessDevKill.
/// </summary>
/// <remarks>
/// Nunca se enseña la línea entera, que puede llevar claves. Una opción que no se conoce, con su valor aparte
/// (<c>node --token abc server.js</c>), no se puede distinguir de un script y se enseña el valor.
/// </remarks>
public static class LaunchSummary
{
    /// <summary>Lo propio de cada ejecutable. Va por separado porque las opciones chocan: <c>-p</c> es una ruta en Java y código en Node.</summary>
    /// <param name="WithValue">Opciones cuyo valor va en el argumento siguiente.</param>
    /// <param name="Verbs">Verbos que no dicen qué se ejecuta: vale lo que venga detrás.</param>
    /// <param name="Code">Verbos a los que sigue código: se enseña el verbo y nada más.</param>
    private sealed record Syntax(string[] WithValue, string[] Verbs, string[] Code);

    private static readonly string[] _withValue =
    [
        // Node
        "-r", "--require", "--import", "--loader", "--experimental-loader", "-C", "--conditions", "--env-file", "--title",
        "--watch-path",

        // Python
        "-X", "-W",

        // .NET
        "--fx-version", "--roll-forward", "--runtimeconfig", "--depsfile", "--additionalprobingpath", "--additional-deps",
    ];

    private static readonly Syntax _plain = new([], [], []);

    private static readonly Syntax _java = new(
        [
            "-cp", "-classpath", "--class-path", "-p", "--module-path", "--upgrade-module-path", "--add-modules", "--add-opens",
            "--add-exports", "--add-reads", "--patch-module", "--limit-modules", "--enable-native-access", "--source",
        ],
        [], []);

    private static readonly Syntax _deno = new(
        ["-c", "--config", "--import-map", "--lock", "--cert", "--location", "-L", "--log-level", "--port"],
        ["run", "serve", "task", "test", "bench"], ["eval"]);

    private static readonly Syntax _bun = new(
        ["-c", "--config", "--cwd", "--preload", "--env-file", "--tsconfig-override", "--port"],
        ["run", "x", "test"], ["exec"]);

    /// <summary>Qué ejecuta el proceso, o <c>null</c> si la línea no lo dice.</summary>
    /// <param name="arguments">La línea de comandos separada, con el ejecutable en primer lugar.</param>
    public static string? Script(IReadOnlyList<string> arguments)
    {
        Syntax syntax = SyntaxOf(arguments);
        string? verb = null;
        for (int i = 1; i < arguments.Count; i++)
        {
            string argument = arguments[i];

            // Antes que nada: en Deno y Bun, -c lleva un archivo y no código.
            if (syntax.WithValue.Contains(argument) || _withValue.Contains(argument))
            {
                i++;
                continue;
            }

            if (argument == "-m") return i + 1 < arguments.Count ? $"-m {arguments[i + 1]}" : null;
            if (argument is "-e" or "-p" or "-c" or "--eval" or "--print" || syntax.Code.Contains(argument)) return argument;
            if (argument == "exec") continue;

            // Solo el primero: en «bun run test», test es el script y no otro verbo.
            if (verb is null && syntax.Verbs.Contains(argument)) verb = argument;
            else if (!argument.StartsWith('-')) return ShortName(argument);
        }

        return verb;
    }

    /// <summary>El proyecto: el último tramo de la carpeta de trabajo, o <c>null</c> si es la raíz o una de Windows.</summary>
    public static string? Project(string? folder)
    {
        string name = Path.GetFileName((folder ?? "").TrimEnd('\\', '/'));
        return name.Length == 0 || name.EndsWith(':') || name.ToUpperInvariant() is "SYSTEM32" or "SYSWOW64" or "WINDOWS" ? null : name;
    }

    /// <summary>El paquete si vive en <c>node_modules</c>; si no, el archivo.</summary>
    private static string ShortName(string path)
    {
        // Resolviendo «..»: los lanzadores de npm llaman a node_modules\.bin\..\vite\bin\vite.js.
        var parts = new List<string>();
        foreach (string part in path.Split('\\', '/'))
        {
            if (part is "" or ".") continue;
            if (part != "..") parts.Add(part);
            else if (parts.Count > 0) parts.RemoveAt(parts.Count - 1);
        }

        // El último, por si hay paquetes anidados: el que se ejecuta es el de dentro.
        int modules = parts.FindLastIndex(p => p.Equals("node_modules", StringComparison.OrdinalIgnoreCase));
        if (modules >= 0 && modules + 1 < parts.Count)
        {
            string package = parts[modules + 1];
            if (package.StartsWith('@') && modules + 2 < parts.Count) return $"{package}/{parts[modules + 2]}";
            if (!package.StartsWith('@') && package != ".bin") return package;
        }

        return parts.Count > 0 ? parts[^1] : path;
    }

    private static Syntax SyntaxOf(IReadOnlyList<string> arguments) =>
        arguments.Count == 0 ? _plain : DevPrograms.Stem(arguments[0].Split('\\', '/')[^1]) switch
        {
            "java" or "javaw" => _java,
            "deno" => _deno,
            "bun" or "bunx" => _bun,
            _ => _plain,
        };
}
