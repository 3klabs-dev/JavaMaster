using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace JavaMaster.Api.Services;

public enum RunStage { Ok, Busy, Unavailable, CompileError, CompileTimedOut, RunTimedOut, RuntimeError }

public class RunResult
{
    public RunStage Stage { get; init; }
    public string StdOut { get; init; } = "";
    public string StdErr { get; init; } = "";
}

/// <summary>
/// Compiles and runs one Practice.java file. Needs a JDK (javac and java on
/// PATH, or Java:BinPath in appsettings).
///
/// WARNING: this runs learner code on the server machine. Fine for development
/// and a school demo. For a public site, run javac/java inside Docker with no
/// network and with memory/CPU limits, or use a service such as Judge0.
/// </summary>
public class JavaRunnerService
{
    private readonly SemaphoreSlim _gate = new(2);   // at most 2 programs at the same time
    private readonly string? _bin;
    private readonly string? _javacPath;

    public JavaRunnerService(IConfiguration config)
    {
        _bin = ResolveBin(config["Java:BinPath"]);
        _javacPath = FindJavac(_bin);
    }

    /// <summary>True when javac could be found at startup.</summary>
    public bool CompilerAvailable => _javacPath != null;

    /// <summary>Full path to javac, for the startup log. Null when it was not found.</summary>
    public string? JavacPath => _javacPath;

    private static string JavacFile => OperatingSystem.IsWindows() ? "javac.exe" : "javac";

    private static string? ResolveBin(string? configured)
    {
        if (!string.IsNullOrWhiteSpace(configured))
            return configured.Trim().Trim('"');

        // A standard JDK installation sets JAVA_HOME.
        var javaHome = Environment.GetEnvironmentVariable("JAVA_HOME");
        if (!string.IsNullOrWhiteSpace(javaHome))
        {
            var bin = Path.Combine(javaHome.Trim().Trim('"'), "bin");
            if (File.Exists(Path.Combine(bin, JavacFile))) return bin;
        }

        // Common Windows install folders. This keeps a local demo working even
        // when the JDK was installed but its bin folder is not on PATH.
        if (OperatingSystem.IsWindows())
        {
            var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var roots = new[]
            {
                Path.Combine(programFiles, "Microsoft"),
                Path.Combine(programFiles, "Java"),
                Path.Combine(programFiles, "Eclipse Adoptium"),
                Path.Combine(programFiles, "Amazon Corretto"),
                Path.Combine(programFiles, "Zulu"),
            };

            foreach (var root in roots)
            {
                if (!Directory.Exists(root)) continue;
                string[] candidates;
                try
                {
                    candidates = Directory.GetDirectories(root, "jdk*", SearchOption.TopDirectoryOnly);
                }
                catch
                {
                    continue;
                }

                foreach (var candidate in candidates.OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase))
                {
                    var bin = Path.Combine(candidate, "bin");
                    if (File.Exists(Path.Combine(bin, JavacFile))) return bin;
                }
            }
        }

        return null;
    }

    private static string? FindJavac(string? bin)
    {
        if (!string.IsNullOrWhiteSpace(bin))
        {
            var path = Path.Combine(bin, JavacFile);
            return File.Exists(path) ? path : null;
        }

        // No configured/auto-detected bin: javac may still be on PATH.
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "")
                     .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var path = Path.Combine(dir.Trim('"'), JavacFile);
            if (File.Exists(path)) return path;
        }

        return null;
    }

    public async Task<RunResult> CompileAndRunAsync(string code)
    {
        if (!await _gate.WaitAsync(TimeSpan.FromSeconds(10)))
            return new RunResult { Stage = RunStage.Busy };

        var dir = Path.Combine(Path.GetTempPath(), "jm-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            try
            {
                await File.WriteAllTextAsync(Path.Combine(dir, "Practice.java"), code, new UTF8Encoding(false));

                var compile = await RunAsync("javac", new[] { "-encoding", "UTF-8", "Practice.java" }, dir, 15000);
                if (compile.TimedOut) return new RunResult { Stage = RunStage.CompileTimedOut };
                if (compile.ExitCode != 0) return new RunResult { Stage = RunStage.CompileError, StdErr = compile.StdErr };

                var run = await RunAsync("java", new[] { "-Xmx64m", "-cp", dir, "Main" }, dir, 5000);
                if (run.TimedOut) return new RunResult { Stage = RunStage.RunTimedOut };
                if (run.ExitCode != 0) return new RunResult { Stage = RunStage.RuntimeError, StdErr = run.StdErr };

                return new RunResult { Stage = RunStage.Ok, StdOut = run.StdOut.Replace("\r\n", "\n").TrimEnd() };
            }
            catch (Exception ex) when (ex is Win32Exception or FileNotFoundException)
            {
                // javac/java is not installed, or Java:BinPath points at the wrong folder.
                return new RunResult { Stage = RunStage.Unavailable };
            }
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { /* temp folder, ignore */ }
            _gate.Release();
        }
    }

    private async Task<(int ExitCode, bool TimedOut, string StdOut, string StdErr)> RunAsync(
        string tool, string[] args, string workDir, int timeoutMs)
    {
        var psi = new ProcessStartInfo(string.IsNullOrEmpty(_bin) ? tool : Path.Combine(_bin, tool))
        {
            WorkingDirectory = workDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);

        using var p = Process.Start(psi) ?? throw new InvalidOperationException("Could not start " + tool);
        var outTask = p.StandardOutput.ReadToEndAsync();
        var errTask = p.StandardError.ReadToEndAsync();

        var timedOut = false;
        using var cts = new CancellationTokenSource(timeoutMs);
        try { await p.WaitForExitAsync(cts.Token); }
        catch (OperationCanceledException)
        {
            timedOut = true;
            try { p.Kill(entireProcessTree: true); } catch { }
        }
        var stdout = await outTask;
        var stderr = await errTask;
        return (timedOut ? -1 : p.ExitCode, timedOut, Clip(stdout), Clip(stderr));
    }

    private static string Clip(string s) => s.Length > 10_000 ? s[..10_000] : s;
}
