using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Processes;
using Timonel.Core.Storage;

namespace Timonel.Core.ViewModels;

/// <summary>Estado de la página Ajustes. Cada cambio se aplica y se guarda al momento.</summary>
/// <param name="settings">Los ajustes en uso.</param>
/// <param name="programs">Los ejecutables de desarrollo.</param>
/// <param name="apply">Guarda y pone en marcha lo que haya cambiado.</param>
public sealed partial class SettingsViewModel(AppSettings settings, DevPrograms programs, Action apply) : ObservableObject
{
    /// <summary>Los nombres de las combinaciones, en el orden de <see cref="HotkeyChoice"/>.</summary>
    public static IReadOnlyList<string> HotkeyNames { get; } = ["Ctrl+Alt+K", "Ctrl+Alt+Mayús+K", "Ctrl+Alt+F12"];

    /// <summary>Los ejecutables que añadió el usuario.</summary>
    public ObservableCollection<string> CustomPrograms { get; } = [.. programs.Custom];

    /// <summary>Por qué no se añadió el último ejecutable; vacío si se añadió.</summary>
    [ObservableProperty]
    public partial string ProgramError { get; private set; } = "";

    /// <summary>Por qué no funciona el atajo; vacío si funciona o está apagado.</summary>
    [ObservableProperty]
    public partial string HotkeyError { get; set; } = "";

    public bool ZombieFinder
    {
        get => settings.ZombieFinder;
        set => Change(settings.ZombieFinder != value, () => settings.ZombieFinder = value, nameof(ZombieFinder));
    }

    /// <summary>En <see cref="double"/> porque es lo que da la caja de número, que vacía vale <see cref="double.NaN"/>.</summary>
    public double ZombieMinutes
    {
        get => settings.ZombieMinutes;
        set => ChangeNumber(value, settings.ZombieMinutes, v => settings.ZombieMinutes = v, nameof(ZombieMinutes));
    }

    public bool SilentUpdates
    {
        get => settings.SilentUpdates;
        set => Change(settings.SilentUpdates != value, () => settings.SilentUpdates = value, nameof(SilentUpdates));
    }

    public bool SinglePermission
    {
        get => settings.SinglePermission;
        set => Change(settings.SinglePermission != value, () => settings.SinglePermission = value, nameof(SinglePermission));
    }

    public bool NotifyUpdates
    {
        get => settings.NotifyUpdates;
        set => Change(settings.NotifyUpdates != value, () => settings.NotifyUpdates = value, nameof(NotifyUpdates));
    }

    public bool AutoKill
    {
        get => settings.AutoKill;
        set => Change(settings.AutoKill != value, () => settings.AutoKill = value, nameof(AutoKill));
    }

    public double AutoKillMegabytes
    {
        get => settings.AutoKillMegabytes;
        set => ChangeNumber(value, settings.AutoKillMegabytes, v => settings.AutoKillMegabytes = v, nameof(AutoKillMegabytes));
    }

    public bool Hotkey
    {
        get => settings.Hotkey;
        set => Change(settings.Hotkey != value, () => settings.Hotkey = value, nameof(Hotkey));
    }

    public int HotkeyIndex
    {
        get => (int)settings.HotkeyChoice;
        set => Change(value >= 0 && value != HotkeyIndex, () => settings.HotkeyChoice = (HotkeyChoice)value, nameof(HotkeyIndex));
    }

    /// <summary>Añade un ejecutable. Devuelve si se añadió.</summary>
    public bool AddProgram(string name)
    {
        bool added = programs.Add(name);
        ProgramError = added ? ""
            : name.Trim().Length == 0 ? "Escribe el nombre del ejecutable, por ejemplo miapi.exe."
            : programs.Contains(name) ? "Ya está en la lista o viene de fábrica."
            : "Windows depende de él, así que no se puede tratar como de desarrollo.";
        if (added) SavePrograms();
        return added;
    }

    public void RemoveProgram(string name)
    {
        programs.Remove(name);
        SavePrograms();
    }

    private void SavePrograms()
    {
        settings.DevPrograms = [.. programs.Custom];
        CustomPrograms.Clear();
        foreach (string name in programs.Custom) CustomPrograms.Add(name);
        apply();
    }

    private void Change(bool isDifferent, Action change, string property)
    {
        if (!isDifferent) return;

        change();
        OnPropertyChanged(property);
        apply();
    }

    private void ChangeNumber(double value, int current, Action<int> change, string property)
    {
        if (double.IsNaN(value) || (int)value == current)
        {
            // La caja quedó vacía: se le devuelve lo que había.
            OnPropertyChanged(property);
            return;
        }

        Change(true, () => change((int)value), property);
    }
}
