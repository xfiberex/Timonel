using System.Runtime.InteropServices;
using System.Text;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;

namespace Timonel.UiTests;

/// <summary>
/// Con un winget de mentira: escribe como el de verdad y anota lo que se le pide, pero no instala nada. La app solo lo
/// acepta compilada en Debug.
/// </summary>
public sealed partial class ProgramsTests : IDisposable
{
    private const uint QueryEndSession = 0x11;

    private const string Script = """
        [Console]::OutputEncoding = [Text.Encoding]::UTF8
        Add-Content "$PSScriptRoot\pedido.txt" ($args -join ' ') -Encoding UTF8
        if ($args[0] -eq 'search') {
            Write-Host 'Nombre  Id             Versión Coincidencia Origen'
            Write-Host '--------------------------------------------------'
            Write-Host 'Bruma   Prueba.Bruma   1.0.0   Tag: bruma   winget'
            Write-Host 'Dársena Prueba.Darsena 2.0.0                winget'
            exit 0
        }
        if ($args[0] -eq 'list') {
            Write-Host 'Nombre      Id                                    Versión Disponible Origen'
            Write-Host '---------------------------------------------------------------------------'
            if (-not (Test-Path "$PSScriptRoot\quitado.txt")) {
                Write-Host 'Bruma       Prueba.Bruma                          1.0.0              winget'
            }
            if (Test-Path "$PSScriptRoot\muchos.txt") {
                1..30 | ForEach-Object { Write-Host ("Programa $_".PadRight(12) + "Prueba.P$_".PadRight(38) + '1.0.0              winget') }
            }
            Write-Host 'Componente  MSIX\Microsoft.VCLibs.140_14.0_x64   14.0'
            exit 0
        }
        if ($args[0] -eq 'uninstall') {
            if (Test-Path "$PSScriptRoot\lento.txt") { Start-Sleep -Seconds 3; Set-Content "$PSScriptRoot\quitado.txt" '' }
            exit 0
        }
        if ($args -notcontains '--id') {
            Write-Host 'Nombre     Id           Versión Disponible Origen'
            Write-Host '--------------------------------------------------'
            Write-Host 'Aldaba     Prueba.Uno   1.0.0   2.0.0      winget'
            Write-Host 'Brújula    Prueba.Dos   1.0.0   1.1.0      winget'
            Write-Host 'Cabrestante Prueba.Tres Unknown 3.0.0      winget'
            Write-Host '3 actualizaciones disponibles.'
            exit 0
        }
        Write-Host 'Descargando https://example.test/instalador.exe'
        1..40 | ForEach-Object { [Console]::Write("`r  $_.0 MB / 40.0 MB"); Start-Sleep -Milliseconds 125 }
        Write-Host ''
        Write-Host 'Iniciando la instalación...'
        Start-Sleep -Milliseconds 800
        if ($args -contains 'Prueba.Dos') { exit -1978334975 }
        exit 0
        """;

    private readonly string _folder = Directory.CreateTempSubdirectory("timonel-winget").FullName;
    private readonly string _launcher;
    private AppSession _session;

    public ProgramsTests()
    {
        File.WriteAllText(Path.Combine(_folder, "winget.ps1"), Script, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        _launcher = Path.Combine(_folder, "winget.cmd");
        File.WriteAllText(_launcher, "@powershell -NoProfile -ExecutionPolicy Bypass -File \"%~dp0winget.ps1\" %*\r\n@exit /b %ERRORLEVEL%\r\n");
        _session = OpenApp();
    }

    private AppSession OpenApp(string? settings = null)
    {
        _session = new AppSession(settings, _launcher);
        _session.Open("programs");
        AppSession.Until(() => Rows.Length == 3, "La primera visita no consulta sola.");
        return _session;
    }

    private AutomationElement[] Rows => _session.Find("ProgramList").FindAllChildren(cf => cf.ByControlType(ControlType.ListItem));

    private void OpenTab(string id) => _session.Find(id).Patterns.SelectionItem.Pattern.Select();

    private string[] Asked => [.. File.ReadAllLines(Path.Combine(_folder, "pedido.txt")).Where(l => l.Contains("--id"))];

    public void Dispose()
    {
        _session.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Selected_AreUpdatedOneByOne_AndAFailureIsExplainedInItsRow()
    {
        _session.AssertHeaderIsAligned(Rows[0], Rows[0].Name.Split(',')[0], "Cambio");
        Rows[0].Patterns.SelectionItem.Pattern.AddToSelection();
        Rows[1].Patterns.SelectionItem.Pattern.AddToSelection();
        AppSession.Until(() => _session.Find("UpdateSelected").Name == "Actualizar 2", "El botón no cuenta los elegidos.");
        _session.Find("UpdateSelected").AsButton().Invoke();

        AppSession.Until(() => Rows[0].Name.Contains("Descargando, "), "No se ve el avance de la descarga.");
        Assert.Contains("En espera", Rows[1].Name);
        AppSession.Until(() => Rows[0].Name.EndsWith("Actualizado", StringComparison.Ordinal), "El primero no termina.");
        AppSession.Until(() => Rows[1].Name.Contains("Está abierto"), "No explica por qué falló el segundo.");
        Assert.Equal(2, Asked.Length);
        Assert.All(Asked, a => Assert.Contains("--exact", a));

        _session.Find("More").AsButton().Invoke();
        _session.Press("Historial de actualizaciones", ControlType.MenuItem);
        AppSession.Until(() => _session.HasText("de 1.0.0 a 1.1.0. Falló:"), "El historial no cuenta el fallo.");
    }

    /// <summary>Lo que se cuenta sale debajo de los botones, sin moverlos, y en otra pestaña no se queda hablando de una fila que no está.</summary>
    [Fact]
    public void Notices_DoNotMoveTheButtons_NorFollowToAnotherTab()
    {
        int place = _session.PlaceOf("CheckUpdates").Y;
        Rows[1].Patterns.SelectionItem.Pattern.AddToSelection();
        AppSession.Until(() => _session.Find("UpdateSelected").IsEnabled, "No deja actualizar.");
        _session.Find("UpdateSelected").AsButton().Invoke();
        AppSession.Until(() => Top("CancelWork") > 0, "No enseña el avance.");
        Assert.Equal(place, Top("CheckUpdates"));

        AppSession.Until(() => _session.HasText("el motivo está en su fila"), "No cuenta el resultado.");
        Assert.Equal(place, Top("CheckUpdates"));
        Assert.True(Top("WorkResult") > place, "El aviso no sale debajo de los botones.");

        OpenTab("TabInstalled");
        AppSession.Until(() => Rows.Length == 1, "La lista no se llena.");
        Assert.False(_session.HasText("el motivo está en su fila"), "El aviso sigue en una pestaña donde esa fila no está.");
    }

    /// <summary>Si acaba mientras se mira otra pestaña, se cuenta allí, diciendo de cuál es.</summary>
    [Fact]
    public void Update_ThatEndsWhileInAnotherTab_SaysWhereItWas()
    {
        Rows[1].Patterns.SelectionItem.Pattern.AddToSelection();
        AppSession.Until(() => _session.Find("UpdateSelected").IsEnabled, "No deja actualizar.");
        _session.Find("UpdateSelected").AsButton().Invoke();
        AppSession.Until(() => Rows[1].Name.Contains("Descargando, "), "No empieza.");
        OpenTab("TabInstalled");
        AppSession.Until(() => _session.HasText("el motivo está en su fila"), "No cuenta el resultado.");
        Assert.Contains(_session.Find("WorkResult").FindAllDescendants(cf => cf.ByControlType(ControlType.Text)), t => t.Name == "Actualizaciones");
    }

    private int Top(string id) => _session.Find(id).BoundingRectangle.Top;

    [Fact]
    public void UpdateAll_AsksFirst_LeavesOutUnknownVersions_AndCanBeCancelled()
    {
        _session.Find("UpdateAll").AsButton().Invoke();
        AppSession.Until(() => _session.HasText("¿Actualizar 2 programas?") && _session.HasText("Queda fuera 1"), "La pregunta no dice qué se queda fuera.");
        _session.Press("Actualizar 2");

        AppSession.Until(() => Rows[0].Name.Contains("Descargando, "), "No empieza.");
        _session.Find("CancelWork").AsButton().Invoke();
        AppSession.Until(() => _session.HasText("sin actualizar."), "No termina de cancelar.");
        Assert.True(_session.HasText("Quedan 2 sin actualizar."), "Cancelar a mitad de la descarga no la corta.");
        Assert.Single(Asked);
    }

    [Theory]
    [InlineData("Spanish")]
    [InlineData("English")]
    public void Buttons_AllFit_InANarrowWindow(string language)
    {
        _session.Dispose();
        OpenApp($$"""{ "Language": "{{language}}" }""");
        foreach (AutomationElement row in Rows) row.Patterns.SelectionItem.Pattern.AddToSelection();
        AppSession.Until(() => _session.Find("UpdateSelected").Name.EndsWith(" 3", StringComparison.Ordinal), "El botón no cuenta los elegidos.");
        _session.AssertFitWhenNarrow("CheckUpdates", "UpdateSelected", "UpdateAll", "More");
    }

    [Fact]
    public void CheckingAgain_KeepsWhatIsChosen()
    {
        foreach (AutomationElement row in Rows.Take(2)) row.Patterns.SelectionItem.Pattern.AddToSelection();
        AppSession.Until(() => _session.Find("UpdateSelected").Name == "Actualizar 2", "El botón no cuenta los elegidos.");
        _session.Find("CheckUpdates").AsButton().Invoke();
        AppSession.Until(() => !_session.Find("CheckUpdates").IsEnabled, "No consulta.");
        AppSession.Until(() => _session.Find("CheckUpdates").IsEnabled, "No acaba de consultar.");
        Assert.Equal([true, true, false], Rows.Select(r => r.Patterns.SelectionItem.Pattern.IsSelected.Value));
        Assert.Equal("Actualizar 2", _session.Find("UpdateSelected").Name);
    }

    /// <summary>Lo que no cabe de una pregunta hay que poder leerlo antes de contestar, también sin ratón.</summary>
    [Fact]
    public void LongQuestion_CanBeReadWithTheKeyboard()
    {
        File.WriteAllText(Path.Combine(_folder, "muchos.txt"), "");
        OpenTab("TabInstalled");
        AppSession.Until(() => _session.HasText("31 instalados"), "La lista no se llena.");
        foreach (AutomationElement row in Rows) row.Patterns.SelectionItem.Pattern.AddToSelection();
        _session.Window.Patterns.Transform.Pattern.Resize(500, 400);
        _session.Find("UninstallSelected").AsButton().Invoke();

        AutomationElement detail = _session.Find("QuestionDetail");
        AppSession.Until(() => detail.Patterns.Scroll.Pattern.VerticallyScrollable.Value, "La pregunta cabe entera, y esta prueba no prueba nada.");
        Assert.True(detail.Properties.IsKeyboardFocusable.Value);
        _session.Press("Cancelar");
        Assert.Empty(Asked);
    }

    [Fact]
    public void Install_SearchesAsksAndMarksWhatIsAlreadyThere()
    {
        OpenTab("TabCatalogue");
        _session.SearchFor("bruma");
        _session.Find("Search").Patterns.Invoke.Pattern.Invoke();
        AppSession.Until(() => Rows.Length == 2 && Rows[0].Name.Contains("ya instalado"), "No busca, o no marca lo que ya está instalado.");

        foreach (AutomationElement row in Rows) row.Patterns.SelectionItem.Pattern.AddToSelection();
        AppSession.Until(() => _session.Find("InstallSelected").IsEnabled, "No deja instalar.");
        Assert.Equal("Instalar", _session.Find("InstallSelected").Name);
        _session.Find("InstallSelected").AsButton().Invoke();
        AppSession.Until(() => _session.HasText("Prueba.Darsena"), "La pregunta no dice qué se instala.");
        _session.Press("Instalar 1 programa");
        AppSession.Until(() => _session.HasText("Se instaló 1 programa."), "No cuenta el resultado.");
        Assert.StartsWith("install --id Prueba.Darsena --exact", Assert.Single(Asked));
    }

    [Fact]
    public void Uninstall_AsksFirst_AndOffersTheLeftoversUnchecked()
    {
        string leftover = Directory.CreateDirectory(Path.Combine(_session.DataFolder, "restos", "Bruma")).FullName;
        OpenTab("TabInstalled");
        AppSession.Until(() => Rows.Length == 1 && _session.HasText("sin contar 1"), "La lista no se llena, o enseña componentes de Windows.");

        Rows[0].Patterns.SelectionItem.Pattern.AddToSelection();
        AppSession.Until(() => _session.Find("UninstallSelected").IsEnabled, "No deja desinstalar.");
        _session.Find("UninstallSelected").AsButton().Invoke();
        _session.Press("Cancelar");
        Thread.Sleep(500);
        Assert.Empty(Asked);

        _session.Find("UninstallSelected").AsButton().Invoke();
        _session.Press("Desinstalar 1 programa");
        AppSession.Until(() => _session.HasText("Puede que haya quedado algo"), "No ofrece los restos.");
        AutomationElement[] folders = _session.Find("LeftoverList").FindAllChildren(cf => cf.ByControlType(ControlType.ListItem));
        Assert.Contains(leftover, Assert.Single(folders).Name);
        Assert.False(folders[0].Patterns.SelectionItem.Pattern.IsSelected.Value, "Los restos vienen marcados.");

        _session.Press("Dejarlo todo");
        AppSession.Until(() => _session.HasText("Se desinstaló 1 programa."), "No cuenta el resultado.");
        Assert.True(Directory.Exists(leftover));
    }

    /// <summary>Quien se va a mirar otra cosa mientras se desinstala no puede perderse cómo acabó.</summary>
    [Fact]
    public void Uninstall_ThatEndsWhileLookingElsewhere_IsToldOnReturn()
    {
        File.WriteAllText(Path.Combine(_folder, "lento.txt"), "");
        string leftover = Directory.CreateDirectory(Path.Combine(_session.DataFolder, "restos", "Bruma")).FullName;
        OpenTab("TabInstalled");
        AppSession.Until(() => Rows.Length == 1, "La lista no se llena.");
        Rows[0].Patterns.SelectionItem.Pattern.AddToSelection();
        AppSession.Until(() => _session.Find("UninstallSelected").IsEnabled, "No deja desinstalar.");
        _session.Find("UninstallSelected").AsButton().Invoke();
        _session.Press("Desinstalar 1 programa");
        AppSession.Until(() => Asked.Length == 1, "No empieza.");
        _session.Open("home");
        AppSession.Until(() => File.Exists(Path.Combine(_folder, "quitado.txt")), "No termina.");
        Thread.Sleep(1500);

        _session.Open("programs");
        AppSession.Until(() => _session.HasText("Puede que haya quedado algo") && _session.HasText(leftover), "No ofrece los restos al volver.");
        _session.Press("Dejarlo todo");
        AppSession.Until(() => _session.HasText("Se desinstaló 1 programa."), "No cuenta el resultado al volver.");
    }

    /// <summary>Las carpetas salen de una coincidencia de nombres: solo se va la que se marca.</summary>
    [Fact]
    public void Leftovers_OnlyTheChosenOnesGoToTheBin()
    {
        string chosen = Directory.CreateDirectory(Path.Combine(_session.DataFolder, "restos", "Bruma")).FullName;
        string other = Directory.CreateDirectory(Path.Combine(_session.DataFolder, "restos", "Prueba", "Bruma")).FullName;
        OpenTab("TabInstalled");
        AppSession.Until(() => Rows.Length == 1, "La lista no se llena.");
        Rows[0].Patterns.SelectionItem.Pattern.AddToSelection();
        AppSession.Until(() => _session.Find("UninstallSelected").IsEnabled, "No deja desinstalar.");
        _session.Find("UninstallSelected").AsButton().Invoke();
        _session.Press("Desinstalar 1 programa");

        AutomationElement[] folders = [];
        AppSession.Until(() => (folders = _session.Find("LeftoverList").FindAllChildren(cf => cf.ByControlType(ControlType.ListItem))).Length == 2, "No ofrece las dos carpetas.");
        folders.Single(f => f.Name.StartsWith(chosen + ",", StringComparison.OrdinalIgnoreCase)).Patterns.SelectionItem.Pattern.AddToSelection();
        _session.Press("Enviar a la papelera");
        AppSession.Until(() => !Directory.Exists(chosen), "La marcada sigue ahí.");
        AppSession.Until(() => _session.HasText("Se desinstaló 1 programa."), "El diálogo no se cierra.");

        Assert.True(Directory.Exists(other), "Se fue una que no estaba marcada.");
        Assert.Equal(["Bruma"], new DirectoryInfo(Path.Combine(_session.DataFolder, "papelera")).GetFileSystemInfos().Select(f => f.Name));
    }

    [Fact]
    public void InstalledList_CanBeReadAgain_AndForgetsWhatWasRemovedElsewhere()
    {
        OpenTab("TabInstalled");
        AppSession.Until(() => Rows.Length == 1 && _session.Find("ReloadInstalled").IsEnabled, "La lista no se llena.");

        File.WriteAllText(Path.Combine(_folder, "quitado.txt"), "");
        _session.Find("ReloadInstalled").AsButton().Invoke();
        AppSession.Until(() => Rows.Length == 0 && _session.HasText("winget no encuentra nada instalado."), "Sigue enseñando lo que ya no está.");
    }

    /// <summary>El lote de verdad, con su proceso aparte. Solo falta la pregunta de Windows, que una prueba no puede contestar.</summary>
    [Fact]
    public void SinglePermission_UpdatesEverythingFromOneProcess()
    {
        _session.Dispose();
        OpenApp("""{ "SinglePermission": true }""");
        Assert.Equal("Programas, 3 actualizaciones", _session.Find("Nav_programs").Name);

        _session.Find("UpdateAll").AsButton().Invoke();
        AppSession.Until(() => _session.HasText("una sola vez"), "La pregunta no dice que el permiso será uno.");
        _session.Press("Actualizar 2");
        AppSession.Until(() => Rows[0].Name.Contains("Descargando, "), "No se ve el avance de la descarga.");
        Assert.Contains(System.Diagnostics.Process.GetProcessesByName("Timonel"), p => p.Id != _session.Window.Properties.ProcessId.Value);
        AppSession.Until(() => Rows[0].Name.EndsWith("Actualizado", StringComparison.Ordinal), "El primero no termina.");
        AppSession.Until(() => Rows[1].Name.Contains("Está abierto"), "No explica por qué falló el segundo.");
        Assert.Equal(["--id Prueba.Uno", "--id Prueba.Dos"], Asked.Select(a => string.Join(' ', a.Split(' ').SkipWhile(w => w != "--id").Take(2))));
        AppSession.Until(() => _session.Find("Nav_programs").Name == "Programas, 2 actualizaciones", "La cuenta del menú no baja.");
    }

    [Fact]
    public void List_IsSavedAndOpened()
    {
        string path = Path.Combine(_session.DataFolder, "Mis programas.json");
        OpenTab("TabInstalled");
        AppSession.Until(() => _session.Find("ExportList").IsEnabled, "No deja guardar la lista.");
        _session.Find("ExportList").AsButton().Invoke();
        AppSession.Accept(_session.FileDialog()).Invoke();
        AppSession.Until(() => _session.HasText("con 1 programa"), "No cuenta que se guardó.");
        string saved = File.ReadAllText(path);
        Assert.Contains("Prueba.Bruma", saved);

        // Encima de otro archivo, Windows pregunta antes.
        File.WriteAllText(path, saved.Replace("\"PackageIdentifier\"", "\"PackageIdentifier\": \"Prueba.Darsena\" }, { \"PackageIdentifier\"", StringComparison.Ordinal));
        _session.Find("ExportList").AsButton().Invoke();
        AutomationElement dialog = _session.FileDialog();
        AppSession.Accept(dialog).Invoke();
        AutomationElement? question = null;
        AppSession.Until(
            () => (question = dialog.FindFirstDescendant(cf => cf.ByControlType(ControlType.Window))) is not null, "Guarda encima de otro archivo sin preguntar.");

        // El 7 es «No» en los cuadros de Windows, y el 2, «Cancelar».
        question!.FindAllDescendants(cf => cf.ByControlType(ControlType.Button))
            .First(e => e.Properties.AutomationId.ValueOrDefault?.EndsWith('7') == true).Patterns.Invoke.Pattern.Invoke();
        AppSession.Until(() => dialog.FindFirstDescendant(cf => cf.ByControlType(ControlType.Window)) is null, "La pregunta no se cierra.");
        dialog.FindFirstChild(cf => cf.ByAutomationId("2"))!.Patterns.Invoke.Pattern.Invoke();
        AppSession.Until(() => _session.Window.ModalWindows.Length == 0, "El cuadro no se cierra.");
        Assert.Contains("Prueba.Darsena", File.ReadAllText(path));

        OpenTab("TabCatalogue");
        _session.Find("ImportList").AsButton().Invoke();
        dialog = _session.FileDialog();
        dialog.FindFirstDescendant(cf => cf.ByControlType(ControlType.Edit).And(cf.ByAutomationId("1148")))!.Patterns.Value.Pattern.SetValue("Mis programas.json");
        AppSession.Accept(dialog).Invoke();
        AppSession.Until(() => _session.HasText("2 programas, 1 ya instalado"), "No abre la lista.");
        AppSession.Until(() => _session.Find("InstallSelected").IsEnabled, "Lo que falta no viene marcado.");
        Assert.Empty(Asked);
    }

    [Fact]
    public void ClosingTheAppWhileUpdating_AsksFirst()
    {
        Rows[0].Patterns.SelectionItem.Pattern.AddToSelection();
        AppSession.Until(() => _session.Find("UpdateSelected").IsEnabled, "No deja actualizar.");
        _session.Find("UpdateSelected").AsButton().Invoke();
        AppSession.Until(() => Rows[0].Name.Contains("Descargando"), "No empieza.");

        // Lo que pregunta Windows al apagarse, y un instalador que quiere cambiar los archivos de Timonel.
        nint window = _session.Window.Properties.NativeWindowHandle.Value;
        Assert.Equal(0, SendMessage(window, QueryEndSession, 0, 0));

        _session.Window.Close();
        _session.Press("Seguir");
        AppSession.Until(() => Rows[0].Name.EndsWith("Actualizado", StringComparison.Ordinal), "La actualización no siguió.");
        AppSession.Until(() => SendMessage(window, QueryEndSession, 0, 0) == 1, "Al acabar sigue sin dejar que Windows se apague.");
    }

    [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
    private static partial nint SendMessage(nint window, uint message, nint wParam, nint lParam);
}
