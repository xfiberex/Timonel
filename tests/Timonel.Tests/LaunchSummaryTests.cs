using Timonel.Core.Processes;

namespace Timonel.Tests;

/// <summary>Los casos vienen de ProcessDevKill, donde muchos salieron de líneas de comandos reales.</summary>
public class LaunchSummaryTests
{
    [Theory]
    [InlineData("vite", "node.exe", @"C:\web\node_modules\vite\bin\vite.js", "--port", "5173")]
    [InlineData("@tauri-apps/cli", "node.exe", @"C:\app\node_modules\@tauri-apps\cli\tauri.js", "dev")]
    [InlineData("vite", "node", @"C:\p\node_modules\.bin\\..\vite\bin\vite.js")]
    [InlineData("@tauri-apps/cli", "node", @"C:\p\node_modules\.bin\\..\@tauri-apps\cli\tauri.js", "dev")]
    [InlineData("vite", "node", @"C:\p\node_modules\.bin\vite")]
    [InlineData("server.js", "node", "--inspect", "/srv/api/server.js")]
    [InlineData("App.dll", "dotnet.exe", "exec", @"C:\bin\App.dll")]
    [InlineData("-m uvicorn", "python.exe", "-m", "uvicorn", "main:app")]
    [InlineData("run", "node", "run", "x.js")]
    public void Script_IsNamedByItsPackageOrFile(string expected, params string[] arguments) =>
        Assert.Equal(expected, LaunchSummary.Script(arguments));

    [Theory]
    [InlineData("app.ts", "node", "-r", "ts-node/register", "app.ts")]
    [InlineData("server.mjs", "node", "--require", "dotenv/config", "--import", "tsx", "server.mjs")]
    [InlineData("manage.py", "python", "-W", "ignore", "-X", "dev", "manage.py", "runserver")]
    [InlineData("app.dll", "dotnet", "exec", "--runtimeconfig", "app.runtimeconfig.json", "app.dll")]
    [InlineData("app.js", "node", "--require=dotenv/config", "app.js")]
    [InlineData("app.py", "python", "-Xutf8", "app.py")]
    [InlineData("-m uvicorn", "python", "-X", "dev", "-m", "uvicorn", "app:app")]
    [InlineData(null, "node", "-r")]
    [InlineData(null, "python", "-m")]
    [InlineData(null, "node.exe")]
    public void OptionValues_AreNotTakenForTheScript(string? expected, params string[] arguments) =>
        Assert.Equal(expected, LaunchSummary.Script(arguments));

    /// <summary>Lo que no puede pasar: que código en línea, que puede llevar claves, acabe en pantalla.</summary>
    [Theory]
    [InlineData("-e", "node", "-e", "fetch('https://user:secreto@host')")]
    [InlineData("-p", "node", "-p", "process.env.TOKEN")]
    [InlineData("-c", "python", "-c", "import os")]
    [InlineData("eval", "deno", "eval", "fetch('https://user:secreto@host')")]
    [InlineData("exec", "bun", "exec", "curl -u user:secreto host")]
    [InlineData("server.js", "node", "--token=abc123", "server.js")]
    public void InlineCode_IsNeverShown(string expected, params string[] arguments) =>
        Assert.Equal(expected, LaunchSummary.Script(arguments));

    [Theory]
    [InlineData("com.app.Main", @"C:\jdk\bin\java.exe", "-Xmx512m", "-cp", @"C:\a.jar;C:\b.jar", "com.app.Main", "8.5")]
    [InlineData("api-0.0.1.jar", "java", "-jar", @"C:\api\target\api-0.0.1.jar", "--server.port=8080")]
    [InlineData("-m com.app/com.app.Main", "javaw.exe", "--add-opens", "java.base/java.lang=ALL-UNNAMED", "-p", @"C:\mods", "-m", "com.app/com.app.Main")]
    [InlineData("main.ts", "deno.exe", "run", "-A", "main.ts")]
    [InlineData("server.ts", "deno", "serve", "--port", "8000", "server.ts")]
    [InlineData("dev", "deno", "task", "dev")]
    [InlineData("lsp", "deno.exe", "lsp")]
    [InlineData("main.ts", "deno", "run", "-c", "deno.json", "main.ts")]
    [InlineData("test", "deno", "test")]
    [InlineData("dev", "bun", "--cwd", @"C:\web", "run", "dev")]
    [InlineData("vite", "bunx.exe", "vite")]
    [InlineData("test", "bun", "run", "test")]
    public void EachRuntime_HasItsOwnSyntax(string expected, params string[] arguments) =>
        Assert.Equal(expected, LaunchSummary.Script(arguments));

    [Theory]
    [InlineData(@"C:\dev\mi-web", "mi-web")]
    [InlineData(@"C:\dev\mi-web\", "mi-web")]
    [InlineData(@"C:\Windows\System32\", null)]
    [InlineData(@"C:\", null)]
    [InlineData(null, null)]
    public void Project_IsTheLastFolder(string? folder, string? expected) => Assert.Equal(expected, LaunchSummary.Project(folder));
}
