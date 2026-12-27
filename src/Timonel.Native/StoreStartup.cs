using System.Xml;
using System.Xml.Linq;
using Microsoft.Win32;
using Timonel.Core.Startup;
using Windows.ApplicationModel;
using Windows.Management.Deployment;

namespace Timonel.Native;

/// <summary>Las aplicaciones de Microsoft Store que se abren con Windows. Cada una lo declara en su manifiesto.</summary>
internal static class StoreStartup
{
    private const string Root = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData";

    /// <summary>Los valores de <c>StartupTaskState</c>.</summary>
    private const int DisabledByUser = 1, Enabled = 2, DisabledByPolicy = 3, EnabledByPolicy = 4;

    public static IEnumerable<StartupEntry> Read(RegistryKey user)
    {
        using RegistryKey? root = user.OpenSubKey(Root);
        if (root is null) yield break;

        var packages = new PackageManager();
        foreach (string family in root.GetSubKeyNames())
        {
            using RegistryKey? app = root.OpenSubKey(family);
            var states = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (string task in app?.GetSubKeyNames() ?? [])
            {
                using RegistryKey? key = app!.OpenSubKey(task);
                if (key?.GetValue("State") is int state) states[task] = state;
            }

            if (states.Count == 0) continue;

            foreach (StartupEntry entry in FromManifest(packages, family, states)) yield return entry;
        }
    }

    /// <summary>Activa o desactiva una, como lo hace la Configuración de Windows.</summary>
    public static StartupExit Set(RegistryKey user, string key, bool isEnabled)
    {
        using RegistryKey? task = user.OpenSubKey($@"{Root}\{key}", writable: true);
        if (task?.GetValue("State") is not int state) return StartupExit.NotFound;
        if (state is DisabledByPolicy or EnabledByPolicy) return StartupExit.Refused;

        task.SetValue("State", isEnabled ? Enabled : DisabledByUser, RegistryValueKind.DWord);
        if (isEnabled) task.SetValue("UserEnabledStartupOnce", 1, RegistryValueKind.DWord);
        else task.SetValue("LastDisabledTime", DateTimeOffset.UtcNow.ToUnixTimeSeconds(), RegistryValueKind.QWord);
        return StartupExit.Done;
    }

    private static List<StartupEntry> FromManifest(PackageManager packages, string family, Dictionary<string, int> states)
    {
        var entries = new List<StartupEntry>();
        try
        {
            // Lo desinstalado puede dejar su clave, y una versión anterior, tareas que ya no existen: solo vale lo que diga
            // el manifiesto de ahora.
            if (packages.FindPackagesForUser("", family).FirstOrDefault() is not { } package) return entries;

            string folder = package.InstalledPath;
            foreach (XElement task in XDocument.Load(Path.Combine(folder, "AppxManifest.xml")).Descendants().Where(e => e.Name.LocalName == "StartupTask"))
            {
                if ((string?)task.Attribute("TaskId") is not { } id || !states.TryGetValue(id, out int state)) continue;

                XElement? application = task.Ancestors().FirstOrDefault(e => e.Name.LocalName == "Application");
                string executable = (string?)application?.Attribute("Executable") ?? (string?)task.Parent?.Attribute("Executable") ?? "";
                entries.Add(new StartupEntry(
                    StartupSource.StoreApp, $@"{family}\{id}", package.DisplayName, package.PublisherDisplayName,
                    executable.Length > 0 ? Path.Combine(folder, executable) : "", state is Enabled or EnabledByPolicy)
                {
                    Folder = folder,
                    IsLocked = state is DisabledByPolicy or EnabledByPolicy,
                });
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlException or System.Runtime.InteropServices.COMException)
        {
            // A medio actualizar: esta vez se queda fuera.
        }

        return entries;
    }
}
