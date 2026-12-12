using System.Diagnostics;

namespace FinanceManager.Tests.E2E;

/// <summary>
/// Playwright application fixture running the server in a production-like environment with the
/// test-only CSP reexecution probe explicitly enabled. The probe itself is not part of the
/// production default configuration.
/// </summary>
public sealed class CspProductionWebAppFixture : PlaywrightWebAppFixture
{
    private const string ProductionJwtKey = "test-signing-key-with-sufficient-length-1234567890";
    private string? _publishOutputDirectory;

    /// <summary>Creates the production-like CSP fixture.</summary>
    public CspProductionWebAppFixture()
        : base(new Dictionary<string, string>
        {
            ["ASPNETCORE_ENVIRONMENT"] = "Production",
            ["DOTNET_ENVIRONMENT"] = "Production",
            ["Jwt__Key"] = ProductionJwtKey,
            ["DetailedErrors"] = "false",
            ["https_port"] = "443",
            ["ReverseProxy__KnownProxies"] = "127.0.0.1;::1",
            ["ReverseProxy__KnownNetworks"] = "127.0.0.0/8;::1/128",
            ["Testing__CspReexecutionProbeEnabled"] = "true"
        })
    {
    }

    /// <summary>
    /// Publishes the already built web application so production static-asset endpoints can serve the
    /// compressed and framework assets that are absent from the plain build output.
    /// </summary>
    /// <returns>The published application assembly path.</returns>
    protected override string ResolveWebDllPath()
    {
        _publishOutputDirectory = Path.Combine(Path.GetTempPath(), $"financemanager-csp-publish-{Guid.NewGuid():N}");
        PublishWebApplication(_publishOutputDirectory);

        var webDll = Path.Combine(_publishOutputDirectory, "FinanceManager.Web.dll");
        if (!File.Exists(webDll))
        {
            throw new FileNotFoundException("Could not locate the published FinanceManager.Web.dll.", webDll);
        }

        return webDll;
    }

    /// <summary>
    /// Points the production host at the published web root while retaining the source directory as
    /// content root for the help documents and test release metadata.
    /// </summary>
    /// <param name="startInfo">The server process start information to adjust.</param>
    /// <param name="webDll">The resolved application assembly path.</param>
    protected override void ConfigureServerEnvironment(ProcessStartInfo startInfo, string webDll)
    {
        if (!string.IsNullOrWhiteSpace(_publishOutputDirectory))
        {
            startInfo.Environment["ASPNETCORE_WEBROOT"] = Path.Combine(_publishOutputDirectory, "wwwroot");
        }
    }

    /// <summary>
    /// Removes the temporary publish output after the regular server and browser cleanup.
    /// </summary>
    public override async ValueTask DisposeAsync()
    {
        try
        {
            await base.DisposeAsync();
        }
        finally
        {
            if (!string.IsNullOrWhiteSpace(_publishOutputDirectory) && Directory.Exists(_publishOutputDirectory))
            {
                try
                {
                    Directory.Delete(_publishOutputDirectory, recursive: true);
                }
                catch
                {
                    // Best-effort cleanup only.
                }
            }
        }
    }

    private static void PublishWebApplication(string outputDirectory)
    {
        var projectPath = Path.Combine(GetRepoRoot(), "FinanceManager.Web", "FinanceManager.Web.csproj");
        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"publish \"{projectPath}\" -c Debug --no-build --no-restore -o \"{outputDirectory}\"",
            WorkingDirectory = GetRepoRoot(),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start dotnet publish for the production CSP fixture.");
        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(milliseconds: 120_000))
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch
            {
                // Best-effort cleanup only.
            }

            throw new TimeoutException("dotnet publish for the production CSP fixture timed out.");
        }

        var output = outputTask.GetAwaiter().GetResult();
        var error = errorTask.GetAwaiter().GetResult();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"dotnet publish for the production CSP fixture failed with exit code {process.ExitCode}: {output}{Environment.NewLine}{error}");
        }
    }
}
