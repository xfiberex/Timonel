using System.Net;
using System.Runtime.CompilerServices;
using Timonel.Core.Updating;
using Timonel.Native;

namespace Timonel.Tests;

/// <summary>Lo que se le pide a GitHub y cómo se abre el instalador, sin red y sin abrir nada.</summary>
public sealed class GitHubReleasesTests
{
    private static readonly Uri _address = new("https://example.test/Timonel-Setup-9.9.9.exe");

    [Fact]
    public async Task Latest_IsAskedToGitHub_SayingWhoAsks()
    {
        var network = new FakeNetwork(_ => new(HttpStatusCode.OK) { Content = new StringContent("{}") });

        Assert.Equal("{}", await new GitHubReleases(network).GetLatestAsync(CancellationToken.None));
        HttpRequestMessage request = Assert.Single(network.Asked);
        Assert.Equal("https://api.github.com/repos/xfiberex/Timonel/releases/latest", request.RequestUri!.ToString());

        // Sin él, GitHub contesta 403.
        Assert.Equal("Timonel", request.Headers.UserAgent.ToString());
    }

    [Fact]
    public async Task Latest_WithNothingPublished_IsNull() =>
        Assert.Null(await new GitHubReleases(new FakeNetwork(_ => new(HttpStatusCode.NotFound))).GetLatestAsync(CancellationToken.None));

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(null)]
    public async Task AnyFailure_IsAnIOException(HttpStatusCode? status)
    {
        var source = new GitHubReleases(new FakeNetwork(_ => status is { } code ? new(code) : throw new HttpRequestException("Sin red.")));

        await Assert.ThrowsAsync<IOException>(() => source.GetLatestAsync(CancellationToken.None));
        await Assert.ThrowsAsync<IOException>(() => source.GetTextAsync(_address, CancellationToken.None));
        await Assert.ThrowsAsync<IOException>(() => source.DownloadAsync(_address, Stream.Null, new Progress<double>(), CancellationToken.None));
    }

    [Fact]
    public async Task Download_ArrivesWhole_AndHasALimit()
    {
        byte[] setup = [.. Enumerable.Range(0, 300_000).Select(i => (byte)i)];
        var network = new FakeNetwork(_ => new(HttpStatusCode.OK) { Content = new ByteArrayContent(setup) });
        using var target = new MemoryStream();

        await new GitHubReleases(network, maxBytes: setup.Length).DownloadAsync(_address, target, new Progress<double>(), CancellationToken.None);
        Assert.Equal(setup, target.ToArray());
        await Assert.ThrowsAsync<IOException>(
            () => new GitHubReleases(network, maxBytes: setup.Length - 1).DownloadAsync(_address, Stream.Null, new Progress<double>(), CancellationToken.None));
    }

    [Fact]
    public async Task Download_ThatGoesSilent_Fails_AndCancellingIsNotAFailure()
    {
        var network = new FakeNetwork(_ => new(HttpStatusCode.OK) { Content = new StreamContent(new SilentStream()) });

        await Assert.ThrowsAsync<IOException>(() => new GitHubReleases(network, TimeSpan.FromMilliseconds(300))
            .DownloadAsync(_address, Stream.Null, new Progress<double>(), CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(20)));

        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new GitHubReleases(network)
            .DownloadAsync(_address, Stream.Null, new Progress<double>(), cancellation.Token).WaitAsync(TimeSpan.FromSeconds(20)));
    }

    /// <summary>El instalador entiende <c>/update=1</c>, y con eso vuelve a abrir Timonel al terminar.</summary>
    [Fact]
    public void Setup_IsOpenedAsAnUpdate()
    {
        System.Diagnostics.ProcessStartInfo command = GitHubReleases.SetupCommand(@"C:\x\Timonel-Setup-9.9.9.exe");

        Assert.Equal((@"C:\x\Timonel-Setup-9.9.9.exe", "/SILENT /NORESTART /update=1", true), (command.FileName, command.Arguments, command.UseShellExecute));
        Assert.Contains("{param:update|0}') = '1'", Read("installer", "installer.iss"));
    }

    /// <summary>Si los títulos cambian en un sitio y no en el otro, las notas salen en los dos idiomas a la vez.</summary>
    [Fact]
    public void Notes_AreCutByTheHeadingsTheReleaseWrites()
    {
        string[] lines = Read("release.ps1").Split('\n', StringSplitOptions.TrimEntries);

        Assert.Single(lines, l => l == AppRelease.EnglishHeading);
        Assert.Single(lines, l => l == AppRelease.DownloadHeading);
        Assert.True(Array.IndexOf(lines, AppRelease.EnglishHeading) < Array.IndexOf(lines, AppRelease.DownloadHeading));
    }

    private static string Read(params string[] path) => File.ReadAllText(Path.Combine([Path.GetDirectoryName(ThisFile())!, "..", "..", .. path]));

    private static string ThisFile([CallerFilePath] string path = "") => path;

    private sealed class FakeNetwork(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Asked { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Asked.Add(request);
            return Task.FromResult(answer(request));
        }
    }

    /// <summary>Entrega un poco y se queda callado, como una conexión que se ha perdido sin avisar.</summary>
    private sealed class SilentStream : MemoryStream
    {
        private bool _hasSpoken;

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (_hasSpoken) await Task.Delay(Timeout.Infinite, cancellationToken);
            _hasSpoken = true;
            return 1;
        }
    }
}
