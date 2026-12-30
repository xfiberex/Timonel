using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Processes;
using Timonel.Core.Startup;
using Timonel.Core.Storage;
using Timonel.Core.Text;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.ViewModels;

/// <summary>Estado de la página Ajustes. Cada cambio se aplica y se guarda al momento.</summary>
/// <param name="settings">Los ajustes en uso.</param>
/// <param name="programs">Los ejecutables de desarrollo.</param>
/// <param name="startup">Si se abre con Windows.</param>
/// <param name="apply">Guarda y pone en marcha lo que haya cambiado.</param>
/// <param name="monitor">La lectura de procesos, para saber qué cerraría el Auto-Kill.</param>
/// <param name="guard">Lo que está protegido.</param>
public sealed partial class SettingsViewModel(
    AppSettings settings, DevPrograms programs, IOwnStartup startup, Action apply, ProcessMonitor monitor, ProcessGuard guard) : ObservableObject
{
    /// <summary>Lo último que se pidió al interruptor del Auto-Kill, que puede cambiar mientras se comprueba.</summary>
    private bool _wantsAutoKill;

    private bool _isCheckingAutoKill;

    /// <summary>Los nombres de las combinaciones, en el orden de <see cref="HotkeyChoice"/>.</summary>
    public static string[] HotkeyNames => ["Ctrl+Alt+K", T("Ctrl+Alt+Mayús+K", "Ctrl+Alt+Shift+K"), "Ctrl+Alt+F12"];

    /// <summary>Los idiomas, en el orden de <see cref="LanguageChoice"/>. Cada uno se llama en el suyo, para poder encontrarlo.</summary>
    public static string[] LanguageNames => [T("El de Windows", "Same as Windows"), "Español", "English"];

    /// <summary>Los ejecutables que añadió el usuario.</summary>
    public ObservableCollection<string> CustomPrograms { get; } = [.. programs.Custom];

    /// <summary>Por qué no se añadió el último ejecutable; vacío si se añadió.</summary>
    [ObservableProperty]
    public partial string ProgramError { get; private set; } = "";

    /// <summary>Por qué no funciona el atajo; vacío si funciona o está apagado.</summary>
    [ObservableProperty]
    public partial string HotkeyError { get; set; } = "";

    /// <summary>Por qué no se pudo cambiar <see cref="OpenWithWindows"/>.</summary>
    [ObservableProperty]
    public partial string StartupError { get; private set; } = "";

    public bool OpenWithWindows
    {
        get => startup.IsOn;
        set
        {
            if (value == startup.IsOn) return;

            StartupError = startup.Set(value) ? "" : T(
                "Windows no dejó cambiarlo. Puede que lo impida el antivirus o una directiva de tu organización: compruébalo y vuelve a intentarlo.",
                "Windows didn’t allow the change. Your antivirus or a policy from your organization may be preventing it: check them and try again.");
            OnPropertyChanged();
        }
    }

    public bool KeepInTray
    {
        get => settings.KeepInTray;
        set => Change(settings.KeepInTray != value, () => settings.KeepInTray = value, nameof(KeepInTray));
    }

    public bool CheckForNewVersion
    {
        get => settings.CheckForNewVersion;
        set => Change(settings.CheckForNewVersion != value, () => settings.CheckForNewVersion = value, nameof(CheckForNewVersion));
    }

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

    /// <summary>Se cambia con <see cref="SetAutoKillAsync"/>, que antes de encenderlo mira qué cerraría.</summary>
    public bool AutoKill
    {
        get => settings.AutoKill;
        private set => Change(settings.AutoKill != value, () => settings.AutoKill = value, nameof(AutoKill));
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
    public int LanguageIndex
    {
        get => (int)settings.Language;
        set => Change(value >= 0 && value != LanguageIndex, () => settings.Language = (LanguageChoice)value, nameof(LanguageIndex));
    }

    /// <summary>
    /// Apaga el Auto-Kill al momento, o lo enciende si lo que ya pasa del límite se puede cerrar: sin nada que pase, sin
    /// preguntar. Hasta entonces no se guarda nada.
    /// </summary>
    /// <param name="isOn">Cómo ha quedado el interruptor.</param>
    /// <param name="confirm">Enseña lo que se va a cerrar y devuelve si se acepta.</param>
    public async Task SetAutoKillAsync(bool isOn, Func<string, Task<bool>> confirm)
    {
        _wantsAutoKill = isOn;
        if (!isOn)
        {
            AutoKill = false;
            return;
        }

        // Ya hay una comprobación en marcha: decide ella, con lo último que se haya pedido.
        if (AutoKill || _isCheckingAutoKill) return;

        _isCheckingAutoKill = true;
        try
        {
            await monitor.RefreshAfterChangeAsync();
            if (!_wantsAutoKill) return;

            string? warning = CloseMessages.AutoKillWarning(
                monitor.HasError ? null : Processes.AutoKill.Select(monitor.Processes, guard, settings.AutoKillMegabytes),
                Format.Bytes((ulong)settings.AutoKillMegabytes * 1024 * 1024, CultureInfo.CurrentCulture));
            if (warning is null || await confirm(warning)) AutoKill = _wantsAutoKill;
        }
        finally
        {
            _isCheckingAutoKill = false;

            // Si no se encendió, el interruptor vuelve a como está el ajuste.
            OnPropertyChanged(nameof(AutoKill));
        }
    }

    public bool AddProgram(string name)
    {
        bool added = programs.Add(name);
        ProgramError = added ? ""
            : name.Trim().Length == 0 ? T("Escribe el nombre del ejecutable, por ejemplo miapi.exe.", "Type the name of the executable, for example myapi.exe.")
            : programs.Contains(name) ? T("Ya está en la lista o viene de fábrica.", "It’s already in the list or built in.")
            : T("Windows depende de él, así que no se puede tratar como de desarrollo.", "Windows depends on it, so it can’t be treated as a development program.");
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
