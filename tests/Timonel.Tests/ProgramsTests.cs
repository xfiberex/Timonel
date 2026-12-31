using System.Globalization;
using Timonel.Core.Programs;
using Timonel.Core.Storage;
using Timonel.Core.ViewModels;
using Timonel.Native;

namespace Timonel.Tests;

public sealed class ProgramsTests : IDisposable
{
    /// <summary>Copiada de winget 1.29 en un Windows en español, con la segunda tabla que añade cuando hay programas anclados.</summary>
    private const string Spanish = """
           - 
        Nombre                             Id                                 Versión       Disponible    Origen
        ---------------------------------------------------------------------------------------------------------
        Driver Booster 13                  IObit.DriverBooster                < 14.1.0.572  14.1.0.572    winget
        Git                                Git.Git                            2.56.0.4      2.56.1.2      winget
        Microsoft SQL Server 2025 (64-bit) Microsoft.SQLServer.2025.Developer Unknown       17.0.1000.7   winget
        PostgreSQL 17                      PostgreSQL.PostgreSQL.17           17.11-5       17.12-4       winget
        4 actualizaciones disponibles.

        Los siguientes paquetes tienen una actualización disponible, pero requieren que se especifiquen:
        Nombre Id           Versión Disponible Origen
        ---------------------------------------------
        Slack  Slack.Slack  4.1.0   5.0.0      winget
        """;

    private readonly string _folder = Directory.CreateTempSubdirectory("timonel-programs").FullName;
    private readonly FakeWinget _winget = new();
    private readonly AppSettings _settings = new();
    private readonly UpdateHistory _history;
    private readonly ProgramWorker _worker = new();
    private readonly UpdatesViewModel _viewModel;

    public ProgramsTests()
    {
        _history = new UpdateHistory(new JsonFile<List<UpdateRecord>>(Path.Combine(_folder, "updates.json")));
        _viewModel = new UpdatesViewModel(
            _winget, _worker, new SinglePermission(new FakeElevatedWinget { IsAvailable = false }, _settings), _history, _settings, () => { }, TimeProvider.System, CultureInfo.GetCultureInfo("es-ES"));
        _winget.Updates = [new("Zeta", "a.zeta", "1.0", "2.0", "winget"), new("Beta", "a.beta", "1.0", "1.1", "winget"), new("Gama", "a.gama", "Unknown", "3.0", "winget")];
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Table_IsReadByPosition_WhateverTheLanguage()
    {
        IReadOnlyList<ProgramUpdate> updates = WingetOutput.ParseUpdates(Spanish);

        Assert.Equal(["IObit.DriverBooster", "Git.Git", "Microsoft.SQLServer.2025.Developer", "PostgreSQL.PostgreSQL.17", "Slack.Slack"], updates.Select(u => u.Id));
        Assert.Equal(new ProgramUpdate("Git", "Git.Git", "2.56.0.4", "2.56.1.2", "winget"), updates[1]);
        Assert.Equal("< 14.1.0.572", updates[0].Installed);
    }

    /// <summary>Volver a instalar cada vez lo que no se sabe qué versión tiene no es ponerse al día.</summary>
    [Fact]
    public void UpdateAll_LeavesOutUnknownVersionsAndPinnedPrograms() =>
        Assert.Equal(["Git.Git", "PostgreSQL.PostgreSQL.17"], WingetOutput.ParseUpdates(Spanish).Where(u => u.IsForAll).Select(u => u.Id));

    /// <summary>Con lo demás al día, los que hay que nombrar uno a uno son la única tabla.</summary>
    [Fact]
    public void UpdateAll_LeavesOutPinnedPrograms_WhenThereIsNothingElse() =>
        Assert.False(Assert.Single(WingetOutput.ParseUpdates(Spanish[Spanish.IndexOf("Los siguientes", StringComparison.Ordinal)..])).IsForAll);

    /// <summary>Sin conexión con el catálogo, winget lo dice delante de la tabla de siempre.</summary>
    [Fact]
    public void UpdateAll_KeepsTheNormalTable_AfterAWarning() =>
        Assert.Equal(["Git.Git", "PostgreSQL.PostgreSQL.17"], WingetOutput.ParseUpdates(
            "Error al intentar actualizar el origen: winget\r\n" + Spanish[Spanish.IndexOf("Nombre", StringComparison.Ordinal)..]).Where(u => u.IsForAll).Select(u => u.Id));

    [Theory]
    [InlineData("")]
    [InlineData("No se encontró ningún paquete instalado que coincida con los criterios de entrada.")]
    public void NoTable_MeansNoUpdates(string output) => Assert.Empty(WingetOutput.ParseUpdates(output));

    /// <summary>winget redibuja su indicador con retornos sueltos en la misma línea que la cabecera.</summary>
    [Fact]
    public void Table_SurvivesTheSpinnerBeforeTheHeader() =>
        Assert.Equal("Git.Git", Assert.Single(WingetOutput.ParseUpdates(
            "\r   - \r   \\ \rName Id      Version Available Source\r\n--------------------------------------\r\nGit  Git.Git 2.1     2.2       winget\r\n")).Id);

    [Theory]
    [InlineData("1.2.3", "2.0.0", VersionJump.Major)]
    [InlineData("1.2.3", "1.3.0", VersionJump.Minor)]
    [InlineData("1.2.3", "1.2.4", VersionJump.Patch)]
    [InlineData("1.2", "1.2.1", VersionJump.Patch)]
    [InlineData("17.11-5", "17.12-4", VersionJump.Minor)]
    [InlineData("17.11-5", "17.11-6", VersionJump.Patch)]
    [InlineData("2.0", "1.0", VersionJump.Unknown)]
    [InlineData("Unknown", "1.0", VersionJump.Unknown)]
    [InlineData("< 14.1", "14.1", VersionJump.Unknown)]
    public void Jump_IsSetByTheFirstPartThatChanges(string installed, string available, VersionJump expected) =>
        Assert.Equal(expected, ProgramVersion.Jump(installed, available));

    [Theory]
    [InlineData("  ██████▒▒▒▒  45,5 MB / 91,0 MB", 50.0)]
    [InlineData("512 KB / 1.00 MB", 50.0)]
    [InlineData("Descargando https://x/y.exe", null)]
    public void Percent_ComesFromTheSizes(string line, double? expected) => Assert.Equal(expected, WingetOutput.ParsePercent(line));

    [Fact]
    public void Phase_GoesFromDownloadToInstall_WithoutReadingWords()
    {
        var tracker = new PhaseTracker();
        UpdatePhase[] phases =
        [
            .. new[]
            {
                "Encontrado Git [Git.Git] Versión 2.56",
                "Descargando https://github.com/git.exe",
                "  ███▒▒▒  1.0 MB / 4.0 MB",
                "  ██████  4.0 MB / 4.0 MB",
                "El hash del instalador se verificó correctamente",
                "Iniciando instalación del paquete...",
            }.Select(l => tracker.Read(l).Phase),
        ];

        Assert.Equal(
            [UpdatePhase.Preparing, UpdatePhase.Downloading, UpdatePhase.Downloading, UpdatePhase.Downloading, UpdatePhase.Installing, UpdatePhase.Installing],
            phases);
    }

    /// <summary>Lo peligroso sería lo contrario: creer que descarga cuando ya instala, y cortar un instalador.</summary>
    [Fact]
    public void Phase_WithoutAnyProgress_StillKnowsItIsInstalling()
    {
        var tracker = new PhaseTracker();
        tracker.Read("Descargando https://x/y.exe");

        Assert.Equal(UpdatePhase.Installing, tracker.Read("Hash verificado").Phase);
    }

    [Theory]
    [InlineData(0x8A150011, "", "no se ha ejecutado")]
    [InlineData(0x8A150101, "", "Está abierto")]
    [InlineData(0x8A15008E, "Desinstale el paquete", "desde el propio programa")]
    [InlineData(0x8A150006, "Error del instalador, código de salida: 1223", "Se canceló")]
    [InlineData(0x8A150006, "Error del instalador, código de salida: 1223.", "Se canceló")]
    [InlineData(0x8A150006, "Falló la versión 1.1223.0", "Falló la versión 1.1223.0")]
    [InlineData(0x8A150006, "Falló https://x.test/1223/a.exe", "Falló https://x.test/1223/a.exe")]
    [InlineData(0x8A150006, "Error del instalador, código de salida: 1603", "1603")]
    [InlineData(0x8A150006, "", "0x8A150006")]
    public void Failure_IsExplainedByItsCode(uint code, string output, string expected) =>
        Assert.Contains(expected, WingetOutput.ExplainFailure(new WingetResult(unchecked((int)code), output)));

    [Fact]
    public async Task Check_ShowsThePrograms_ByName()
    {
        await _viewModel.CheckAsync();

        Assert.Equal(["Beta", "Gama", "Zeta"], Names);
        Assert.Equal($"Beta, {_viewModel.Rows[0].Update.Id}, versión 1.0, disponible 1.1, cambio menor", _viewModel.Rows[0].ToString());
        Assert.Equal(["Beta", "Zeta"], _viewModel.ForAll().Select(r => r.Name));

        // El día también: el texto se queda escrito aunque pasen varios.
        Assert.Matches(@"^Última consulta: \d{1,2}/\d{1,2}/\d{4} ", _viewModel.Summary);
        Assert.Equal("Suele traer mejoras, sin cambiar lo que ya usas", _viewModel.Rows[0].JumpTip);
    }

    [Fact]
    public async Task Check_ThatFails_KeepsTheListAndSaysWhy()
    {
        await _viewModel.CheckAsync();
        _winget.Problem = "Sin conexión";
        await _viewModel.CheckAsync();

        Assert.Equal("Sin conexión", _viewModel.Error);
        Assert.Equal(3, _viewModel.Rows.Count);
    }

    [Fact]
    public async Task Update_GoesOneByOne_AndAFailureDoesNotStopTheRest()
    {
        await _viewModel.CheckAsync();
        _winget.Results["a.beta"] = new(unchecked((int)0x8A150101), "");
        string summary = await _viewModel.UpdateAsync([.. _viewModel.Rows]);

        Assert.Equal(["a.beta", "a.gama", "a.zeta"], _winget.Asked);
        Assert.Equal([ProgramStatus.Failed, ProgramStatus.Done, ProgramStatus.Done], _viewModel.Rows.Select(r => r.Status));
        Assert.Equal("Se actualizaron 2 programas. No se pudo con Beta: el motivo está en su fila.", summary);
        Assert.Equal(["Zeta", "Gama", "Beta"], _history.Records.Select(r => r.Name));
        Assert.Contains("abierto", _history.Records[^1].Problem);

        // Lo actualizado no se vuelve a pedir; lo que falló, sí.
        Assert.Equal(["Beta"], _viewModel.ForAll().Select(r => r.Name));
    }

    /// <summary>También la consulta diaria, que llega sin que nadie la pida: la lista puede estar elegida, y sus fallos a medio leer.</summary>
    [Fact]
    public async Task Check_WithTheSameAnswer_LeavesTheRowsAsTheyWere()
    {
        await _viewModel.CheckAsync();
        _winget.Results["a.beta"] = new(unchecked((int)0x8A150101), "");
        await _viewModel.UpdateAsync([_viewModel.Rows[0], _viewModel.Rows[2]]);
        UpdateRow[] before = [.. _viewModel.Rows];
        string reason = before[0].StatusText;
        Assert.NotEqual("", reason);

        await _viewModel.CheckAsync();
        Assert.Equal(["Beta", "Gama", "Zeta"], Names);
        Assert.Same(before[0], _viewModel.Rows[0]);
        Assert.Same(before[1], _viewModel.Rows[1]);
        Assert.Equal((ProgramStatus.Failed, reason), (before[0].Status, before[0].StatusText));

        // Zeta se dio por actualizado, pero winget lo sigue ofreciendo: se puede volver a pedir.
        Assert.Equal(ProgramStatus.None, _viewModel.Rows[2].Status);

        _winget.Updates = [new("Beta", "a.beta", "1.0", "1.2", "winget")];
        await _viewModel.CheckAsync();
        Assert.Equal(("Beta", ProgramStatus.None), (Assert.Single(_viewModel.Rows).Name, _viewModel.Rows[0].Status));
    }

    [Fact]
    public async Task Cancel_StopsBeforeTheNextProgram()
    {
        await _viewModel.CheckAsync();
        _winget.During = _worker.Cancel;
        string summary = await _viewModel.UpdateAsync([.. _viewModel.Rows]);

        Assert.Equal(["a.beta"], _winget.Asked);
        Assert.Equal("Se actualizó 1 programa. Quedan 2 sin actualizar.", summary);
        Assert.Equal(ProgramStatus.None, _viewModel.Rows[1].Status);
        Assert.False(_worker.IsRunning);
    }

    /// <summary>Windows no admite dos instalaciones a la vez. La segunda se pide con un programa que no está en la primera.</summary>
    [Fact]
    public async Task SecondJob_IsRefused_WhileAnotherIsRunning()
    {
        await _viewModel.CheckAsync();
        UpdateRow[] rows = [.. _viewModel.Rows];
        Task<string>? second = null;
        _winget.During = () => second ??= _viewModel.UpdateAsync([rows[2]]);

        Assert.Equal("Se actualizó 1 programa.", await _viewModel.UpdateAsync([rows[0]]));
        Assert.Equal("", await second!);
        Assert.Equal(["a.beta"], _winget.Asked);
        Assert.Equal(ProgramStatus.None, rows[2].Status);
    }

    [Fact]
    public async Task RestartPending_IsASuccessThatIsMentioned()
    {
        await _viewModel.CheckAsync();
        _winget.Results["a.beta"] = new(unchecked((int)0x8A150109), "");

        Assert.Equal("Se actualizó 1 programa. Reinicia Windows para terminar.", await _viewModel.UpdateAsync([_viewModel.Rows[0]]));
    }

    [Fact]
    public async Task SkippedVersion_ComesBackWithTheNextOne_ButExcludedProgramsDoNot()
    {
        await _viewModel.CheckAsync();
        _viewModel.Hide(_viewModel.Rows[0], onlyThisVersion: true);
        _viewModel.Hide(_viewModel.Rows[0], onlyThisVersion: false);
        await _viewModel.CheckAsync();
        Assert.Equal(["Zeta"], Names);
        Assert.Equal([("a.beta", "1.1"), ("a.gama", null)], _viewModel.Hidden);

        _winget.Updates = [new("Beta", "a.beta", "1.0", "1.2", "winget"), new("Gama", "a.gama", "Unknown", "4.0", "winget")];
        await _viewModel.CheckAsync();
        Assert.Equal(["Beta"], Names);

        _viewModel.Unhide("a.gama");
        Assert.Equal(["Beta", "Gama"], Names);
        Assert.Empty(_viewModel.Hidden);
    }

    /// <summary>Como Edge: winget siempre va a fallar, así que se cuenta una vez y «Actualizar todo» no lo vuelve a intentar.</summary>
    [Fact]
    public async Task ProgramsWithAnotherInstaller_LeaveUpdateAll_UntilWingetCanWithThem()
    {
        await _viewModel.CheckAsync();
        _winget.Results["a.beta"] = new(unchecked((int)0x8A15008E), "");
        await _viewModel.UpdateAsync([_viewModel.Rows[0]]);
        Assert.Equal(["Zeta"], _viewModel.ForAll().Select(r => r.Name));

        await _viewModel.CheckAsync();
        Assert.Equal(["Zeta"], _viewModel.ForAll().Select(r => r.Name));
        Assert.Equal(WingetOutput.OtherInstaller, _viewModel.Rows[0].StatusText);

        _winget.Results.Clear();
        await _viewModel.UpdateAsync([_viewModel.Rows[0]]);
        Assert.Empty(_settings.OtherInstallerUpdates);
        Assert.Equal(ProgramStatus.Done, _viewModel.Rows[0].Status);
    }

    [Fact]
    public async Task NothingToUpdate_SaysSo()
    {
        _winget.Updates = [];
        await _viewModel.CheckAsync();

        Assert.Equal("Todo está al día.", _viewModel.EmptyText);
    }

    /// <summary>Contra un winget de mentira, pero con procesos, códigos de salida y retornos sueltos de verdad.</summary>
    [Fact]
    public async Task Client_ReportsProgressAndTheExitCode()
    {
        string path = Script("""
            [Console]::OutputEncoding = [Text.Encoding]::UTF8
            Write-Host "Descargando https://example.test/a.exe"
            1..4 | ForEach-Object { [Console]::Write("`r  $_.0 MB / 4.0 MB") }
            Write-Host ""
            Write-Host "Instalación en marcha"
            Write-Host ($args -join ' ')
            exit -1978334967
            """);
        var progress = new RecordedProgress();
        WingetResult result = await new WingetClient(path).UpdateAsync(_winget.Updates[0], silent: true, progress, CancellationToken.None);

        Assert.True(result.NeedsRestart);
        Assert.Contains("Instalación", result.Output);
        Assert.Contains("--id a.zeta --exact", result.Output);
        Assert.DoesNotContain("MB / ", result.Output);
        Assert.Contains(progress.Seen, p => p is { Phase: UpdatePhase.Downloading, Percent: 100 });
        Assert.Equal(UpdatePhase.Installing, progress.Seen[^1].Phase);
    }

    [Theory]
    [InlineData("Descargando https://example.test/a.exe", true)]
    [InlineData("Descargando https://example.test/a.exe\nHash verificado", false)]
    public async Task Client_OnlyCutsWingetWhileItDownloads(string lines, bool isCut)
    {
        string done = Path.Combine(_folder, "terminado.txt");
        string path = Script($"""
            foreach ($line in '{lines.Replace("\n", "','")}') {"{"} Write-Host $line {"}"}
            Start-Sleep -Seconds 2
            Set-Content '{done}' 'ok'
            """);
        using var cancellation = new CancellationTokenSource();
        UpdatePhase wanted = isCut ? UpdatePhase.Downloading : UpdatePhase.Installing;
        var progress = new RecordedProgress { OnReport = p => { if (p.Phase == wanted) cancellation.Cancel(); } };
        Task<WingetResult> update = new WingetClient(path).UpdateAsync(_winget.Updates[0], silent: true, progress, cancellation.Token);

        if (isCut) await Assert.ThrowsAsync<OperationCanceledException>(() => update);
        else Assert.Equal(0, (await update).ExitCode);
        Assert.Equal(!isCut, File.Exists(done));
    }

    [Fact]
    public async Task Client_ThatGetsNoAnswer_GivesUp_AndCanBeAskedAgain()
    {
        string slow = Path.Combine(_folder, "lento");
        File.WriteAllText(slow, "");
        var client = new WingetClient(Script($$"""
            if (Test-Path '{{slow}}') { Start-Sleep -Seconds 120 }
            Write-Host 'Nombre Id      Versión Origen'
            Write-Host '-------------------------------'
            Write-Host 'Git    Git.Git 2.56.1  winget'
            """), TimeSpan.FromSeconds(3));
        var viewModel = new InstalledViewModel(client, _worker, (_, _) => [], _settings, TimeProvider.System, CultureInfo.InvariantCulture);
        await viewModel.EnsureLoadedAsync().WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Contains("tarda demasiado", viewModel.Error);
        Assert.False(viewModel.IsLoading);

        // Con más paciencia: arrancar PowerShell ya lleva lo suyo, y esto no mide cuánto.
        File.Delete(slow);
        client = new WingetClient(Path.Combine(_folder, "winget.cmd"));
        Assert.Equal("Git.Git", Assert.Single(await client.GetInstalledAsync(CancellationToken.None)).Id);
    }

    [Fact]
    public async Task Client_WithoutWinget_ExplainsHowToGetIt()
    {
        var client = new WingetClient(Path.Combine(_folder, "no-esta.exe"));

        WingetException error = await Assert.ThrowsAsync<WingetException>(() => client.GetUpdatesAsync(CancellationToken.None));
        Assert.Contains("Microsoft Store", error.Message);
    }

    private string[] Names => [.. _viewModel.Rows.Select(r => r.Name)];

    private string Script(string body)
    {
        string script = Path.Combine(_folder, "winget.ps1");
        File.WriteAllText(script, body, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        string launcher = Path.Combine(_folder, "winget.cmd");
        File.WriteAllText(launcher, "@powershell -NoProfile -ExecutionPolicy Bypass -File \"%~dp0winget.ps1\" %*\r\n@exit /b %ERRORLEVEL%\r\n");
        return launcher;
    }

    private sealed class RecordedProgress : IProgress<UpdateProgress>
    {
        public List<UpdateProgress> Seen { get; } = [];

        public Action<UpdateProgress>? OnReport { get; init; }

        public void Report(UpdateProgress value)
        {
            Seen.Add(value);
            OnReport?.Invoke(value);
        }
    }
}
