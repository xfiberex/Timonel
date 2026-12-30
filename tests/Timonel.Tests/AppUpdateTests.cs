using System.Security.Cryptography;
using System.Text;
using Timonel.Core.Storage;
using Timonel.Core.Updating;
using Timonel.Core.ViewModels;
using Timonel.Native;

namespace Timonel.Tests;

/// <summary>Timonel actualizándose a sí mismo, sin red y sin ejecutar nada.</summary>
[Collection("Idioma")]
public sealed class AppUpdateTests : IDisposable
{
    private const string Folder = "https://github.com/xfiberex/Timonel/releases/download/v0.3.0/";
    private const string Setup = Folder + "Timonel-Setup-0.3.0.exe";
    private const string Body = "Más rápido.\r\n\r\n### Añadido\r\n- **La GPU** en `Rendimiento`. Ver [esto](https://x.test).\r\n\r\n## English\r\n\r\nFaster.\r\n\r\n## Descarga / Download\r\n\r\nTimonel-Setup";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"timonel-update-{Guid.NewGuid():N}");
    private readonly FakeSource _source = new() { Latest = Json("v0.3.0", Setup, Setup + ".sha256") };
    private readonly AppSettings _settings = new();
    private readonly ManualTime _time = new();
    private readonly List<string> _launched = [];

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Release_ReadsTheVersionAndTheNotesInTheLanguageOfTheApp()
    {
        AppRelease release = AppRelease.Parse(_source.Latest!)!;
        Assert.Equal((new Version(0, 3, 0), Setup), (release.Version, release.Setup.ToString()));
        Assert.Equal("Más rápido.\n\nAñadido\n• La GPU en Rendimiento. Ver esto.", release.Notes);

        Core.Text.Texts.Use(Core.Text.LanguageChoice.English, System.Globalization.CultureInfo.InvariantCulture);
        try
        {
            Assert.Equal("Faster.", AppRelease.Parse(_source.Latest!)!.Notes);
        }
        finally
        {
            Core.Text.Texts.Use(Core.Text.LanguageChoice.Spanish, System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Lo que salga de aquí se ejecuta como administrador.</summary>
    [Theory]
    [InlineData("v0.3.0", Setup)]
    [InlineData("v0.3.0", Setup, Setup + ".sha512")]
    [InlineData("v0.4.0", Setup, Setup + ".sha256")]
    [InlineData("0.3.0", Setup, Setup + ".sha256")]
    [InlineData("v0.3", Setup, Setup + ".sha256")]
    [InlineData("v0.3.0/../../otro", Setup, Setup + ".sha256")]
    [InlineData("v0.3.0", "https://mal.test/Timonel-Setup-0.3.0.exe", "https://mal.test/Timonel-Setup-0.3.0.exe.sha256")]
    [InlineData("v0.3.0", "https://github.com/otro/Timonel/releases/download/v0.3.0/Timonel-Setup-0.3.0.exe", Setup + ".sha256")]
    [InlineData("v0.3.0", "http://github.com/xfiberex/Timonel/releases/download/v0.3.0/Timonel-Setup-0.3.0.exe", Setup + ".sha256")]
    public void Release_ThatIsNotExactlyWhatWePublish_IsIgnored(string tag, params string[] assets) => Assert.Null(AppRelease.Parse(Json(tag, assets)));

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"tag_name":7,"assets":[]}""")]
    [InlineData("""{"tag_name":"v1.0.0","assets":[{}]}""")]
    public void Release_ThatIsNotOne_IsIgnored(string json) => Assert.Null(AppRelease.Parse(json));

    [Theory]
    [InlineData("0.2.0.0", true)]
    [InlineData("0.2.9", true)]
    [InlineData("0.3.0.0", false)]
    [InlineData("0.10.0", false)]
    public async Task Check_OffersOnlyWhatIsNewer(string current, bool isOffered) =>
        Assert.Equal(isOffered, await new AppUpdater(_source, Version.Parse(current), _folder, FinalPath.Of).CheckAsync(CancellationToken.None) is not null);

    [Fact]
    public async Task Update_ChecksTheSetup_AndNobodyCanChangeItAfterwards()
    {
        AppUpdateViewModel viewModel = Create();
        await viewModel.CheckAsync();
        Assert.Equal("Puedes actualizar a la 0.3.0.", viewModel.StatusText);

        Assert.Equal("", await viewModel.UpdateAsync(new Progress<double>(), CancellationToken.None));
        string path = Assert.Single(_launched);
        Assert.Equal("Timonel-Setup-0.3.0.exe", Path.GetFileName(path));
        Assert.Equal(_source.Setup, File.ReadAllBytes(path));
        Assert.Throws<IOException>(() => File.WriteAllText(path, "otra cosa"));
        Assert.Throws<IOException>(() => File.Delete(path));
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    /// <summary>
    /// La carpeta de datos puede ser un enlace, y quien lo cambie después de la comprobación no puede hacer que se ejecute otra cosa.
    /// </summary>
    [Fact]
    public async Task Update_RunsTheCheckedSetup_EvenIfTheFolderIsRedirected()
    {
        string link = _folder + "-enlace", real = Directory.CreateDirectory(_folder + "-real").FullName, other = Directory.CreateDirectory(_folder + "-otra").FullName;
        try
        {
            MakeLink(link, real);
            var updater = new AppUpdater(_source, new Version(0, 2, 0, 0), Path.Combine(link, "update"), FinalPath.Of);
            AppRelease release = (await updater.CheckAsync(CancellationToken.None))!;
            using VerifiedSetup setup = await updater.DownloadAsync(release, new Progress<double>(), CancellationToken.None);

            Directory.Delete(link);
            MakeLink(link, other);
            Assert.StartsWith(real + "\\", setup.Path, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(_source.Setup, File.ReadAllBytes(setup.Path));
            Assert.ThrowsAny<IOException>(() => Directory.Move(real, real + "2"));
        }
        finally
        {
            Directory.Delete(link);
            Directory.Delete(real, recursive: true);
            Directory.Delete(other);
        }
    }

    /// <summary>Decir «no diste permiso» a quien sí lo dio lo manda a buscar donde no es.</summary>
    [Fact]
    public async Task Update_ThatWindowsDoesNotOpen_IsNotBlamedOnThePermission()
    {
        Assert.Equal(SetupLaunch.Failed, GitHubReleases.Launch(Path.Combine(_folder, "no-existe.exe")));

        AppUpdateViewModel viewModel = Create(SetupLaunch.Failed);
        await viewModel.CheckAsync();
        Assert.StartsWith("Windows no dejó abrir el instalador", await viewModel.UpdateAsync(new Progress<double>(), CancellationToken.None));
    }

    [Theory]
    [InlineData("0000000000000000000000000000000000000000000000000000000000000000")]
    [InlineData("")]
    [InlineData("<html>Error</html>")]
    public async Task Update_WithAnotherHash_DeletesTheSetupWithoutRunningIt(string hash)
    {
        _source.Hash = hash;
        AppUpdateViewModel viewModel = Create();
        await viewModel.CheckAsync();

        Assert.Contains("no es el que se publicó", await viewModel.UpdateAsync(new Progress<double>(), CancellationToken.None));
        Assert.Empty(_launched);
        Assert.False(Directory.Exists(_folder));
    }

    [Fact]
    public async Task Update_WithoutPermissionOrConnection_SaysSo_AndCanBeRepeated()
    {
        AppUpdateViewModel viewModel = Create(SetupLaunch.Denied);
        await viewModel.CheckAsync();
        Assert.Contains("No diste permiso", await viewModel.UpdateAsync(new Progress<double>(), CancellationToken.None));
        Assert.Contains("No diste permiso", await viewModel.UpdateAsync(new Progress<double>(), CancellationToken.None));

        _source.IsOffline = true;
        Assert.Contains("No se pudo descargar", await viewModel.UpdateAsync(new Progress<double>(), CancellationToken.None));
        await viewModel.CheckAsync();
        Assert.Contains("No se pudo consultar", viewModel.StatusText);
    }

    [Fact]
    public async Task Automatic_LooksOnceADay_AndIsSilentWhenItFails()
    {
        _source.Latest = null;
        AppUpdateViewModel viewModel = Create();
        var notices = new List<string>();
        viewModel.Found += notices.Add;

        _source.IsOffline = true;
        await viewModel.CheckAutomaticallyAsync();
        _source.IsOffline = false;
        await viewModel.CheckAutomaticallyAsync();
        await viewModel.CheckAutomaticallyAsync();
        Assert.Equal(2, _source.Asked);
        Assert.Equal("", viewModel.StatusText);

        _source.Latest = Json("v0.3.0", Setup, Setup + ".sha256");
        _time.Advance(AppUpdateViewModel.Interval);
        await viewModel.CheckAutomaticallyAsync();
        Assert.Equal(["Hay una versión nueva de Timonel: 0.3.0"], notices);
        Assert.Equal(notices[0], viewModel.BannerText);

        // Cerrar el aviso vale para esa versión, también la próxima vez que se abra.
        viewModel.DismissBanner();
        Assert.Equal("", viewModel.BannerText);
        AppUpdateViewModel later = Create();
        later.Found += _ => Assert.Fail("Ese aviso ya lo cerró.");
        await later.CheckAutomaticallyAsync();
        Assert.True(later.CanUpdate);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task Automatic_AsksNobody_WhenItIsOffOrTheCopyIsNotInstalled(bool isOn, bool isInstalled)
    {
        _settings.CheckForNewVersion = isOn;
        await Create(isInstalled: isInstalled).CheckAutomaticallyAsync();

        Assert.Equal(0, _source.Asked);
    }

    [Fact]
    public async Task CopyWithoutInstaller_IsToldWhereToGetIt()
    {
        AppUpdateViewModel viewModel = Create(isInstalled: false);
        await viewModel.CheckAsync();

        Assert.False(viewModel.CanUpdate);
        Assert.Contains("descárgala de GitHub", viewModel.StatusText);
    }

    private AppUpdateViewModel Create(SetupLaunch result = SetupLaunch.Started, bool isInstalled = true) => new(
        new AppUpdater(_source, new Version(0, 2, 0, 0), _folder, FinalPath.Of),
        path =>
        {
            if (result == SetupLaunch.Started) _launched.Add(path);
            return result;
        },
        isInstalled, _settings, () => { }, _time);

    private static void MakeLink(string path, string target)
    {
        using var link = System.Diagnostics.Process.Start(
            new System.Diagnostics.ProcessStartInfo("cmd.exe", ["/c", "mklink", "/J", path, target]) { CreateNoWindow = true, RedirectStandardOutput = true })!;
        link.WaitForExit();
    }

    private static string Json(string tag, params string[] assets) => System.Text.Json.JsonSerializer.Serialize(
        new { tag_name = tag, body = Body, assets = assets.Select(a => new { browser_download_url = a }) });

    private sealed class FakeSource : IReleaseSource
    {
        public byte[] Setup { get; } = Encoding.UTF8.GetBytes("un instalador");

        public string? Latest { get; set; }

        public string? Hash { get; set; }

        public bool IsOffline { get; set; }

        public int Asked { get; private set; }

        public Task<string?> GetLatestAsync(CancellationToken cancellation)
        {
            Asked++;
            return IsOffline ? throw new IOException() : Task.FromResult(Latest);
        }

        public Task<string> GetTextAsync(Uri address, CancellationToken cancellation) =>
            Task.FromResult(Hash ?? $"{Convert.ToHexString(SHA256.HashData(Setup))} *Timonel-Setup-0.3.0.exe\r\n");

        public async Task DownloadAsync(Uri address, Stream target, IProgress<double> progress, CancellationToken cancellation)
        {
            if (IsOffline) throw new IOException();
            await target.WriteAsync(Setup, cancellation);
        }
    }
}
