using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace Timonel.Core.Startup;

/// <summary>Una tarea programada que se ejecuta al iniciar sesión, sacada de su definición.</summary>
/// <param name="Command">Lo que abre, tal como está escrito; vacío si no es un programa.</param>
/// <param name="RunsAtOtherTimes">Si además se ejecuta en otros momentos: al desactivarla, deja de hacerlo también en esos.</param>
public sealed record LogonTask(string Command, bool RunsAtOtherTimes)
{
    private const string WindowsFolder = @"\Microsoft\Windows";

    /// <summary>Si una carpeta o una tarea es de las que trae Windows: esas ni se enseñan ni se tocan.</summary>
    public static bool IsOfWindows(string path) => (path.TrimEnd('\\') + '\\').StartsWith(WindowsFolder + '\\', StringComparison.OrdinalIgnoreCase);

    /// <summary>Lee la definición de una tarea.</summary>
    /// <param name="xml">El XML del Programador de tareas.</param>
    /// <param name="isSomeoneElse">Si una cuenta es de otra persona: lo que se abre en su sesión no se abre en esta.</param>
    /// <param name="now">La hora de aquí, para descartar los desencadenadores caducados.</param>
    /// <returns><c>null</c> si no se ejecuta al iniciar sesión esta persona.</returns>
    public static LogonTask? Parse(string xml, Func<string, bool> isSomeoneElse, DateTime now)
    {
        XElement? task;
        try
        {
            task = XDocument.Parse(xml).Root;
        }
        catch (XmlException)
        {
            return null;
        }

        XElement[] triggers = [.. Child(task, "Triggers")?.Elements().Where(t => IsAlive(t, now)) ?? []];
        XElement[] logons = [.. triggers.Where(t => t.Name.LocalName == "LogonTrigger" && !isSomeoneElse(Text(t, "UserId")))];

        // Con esta forma de entrar, la tarea solo corre si su cuenta tiene la sesión abierta.
        XElement? principal = Child(Child(task, "Principals"), "Principal");
        if (logons.Length == 0 || (Text(principal, "LogonType") == "InteractiveToken" && isSomeoneElse(Text(principal, "UserId")))) return null;

        return new LogonTask(
            Text(Child(Child(task, "Actions"), "Exec"), "Command"),
            triggers.Any(t => t.Name.LocalName is not ("LogonTrigger" or "RegistrationTrigger")));
    }

    private static bool IsAlive(XElement trigger, DateTime now) =>
        !Text(trigger, "Enabled").Equals("false", StringComparison.OrdinalIgnoreCase)
        && !(DateTime.TryParse(Text(trigger, "EndBoundary"), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime end) && end < now);

    private static XElement? Child(XElement? parent, string name) => parent?.Elements().FirstOrDefault(e => e.Name.LocalName == name);

    private static string Text(XElement? parent, string name) => Child(parent, name)?.Value.Trim() ?? "";
}
