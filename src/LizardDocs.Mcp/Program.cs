using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

if (args.Length < 2 || !Path.IsPathFullyQualified(args[0]) || !Path.IsPathFullyQualified(args[1]) ||
    !Directory.Exists(args[0]) || !File.Exists(args[1]) ||
    args.Skip(2).Any(a => a is not ("--allow-write" or "--allow-run" or "--allow-deploy")))
{
    Console.Error.WriteLine("Usage: server ABSOLUTE_WORKSPACE ABSOLUTE_CLI_EXECUTABLE_OR_DLL [--allow-write] [--allow-run] [--allow-deploy]");
    return 2;
}
Cli.Root = Path.GetFullPath(args[0]);
Cli.Tool = Path.GetFullPath(args[1]);
Cli.AllowWrite = args.Contains("--allow-write");
Cli.AllowRun = args.Contains("--allow-run");
Cli.AllowDeploy = args.Contains("--allow-deploy");

var builder = Host.CreateApplicationBuilder(Array.Empty<string>());
builder.Logging.ClearProviders();
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Services.AddMcpServer().WithStdioServerTransport().WithToolsFromAssembly();
await builder.Build().RunAsync();
return 0;

internal static class Cli
{
    internal static string Root = "";
    internal static string Tool = "";
    internal static bool AllowWrite, AllowRun, AllowDeploy;
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private const int OutputLimit = 256 * 1024;

    internal static string PathInWorkspace(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || Path.IsPathRooted(path))
            throw new ArgumentException("Use a nonempty workspace-relative path.");
        var full = Path.GetFullPath(path, Root);
        var relative = Path.GetRelativePath(Root, full);
        if (relative == ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) || Path.IsPathRooted(relative))
            throw new ArgumentException("Path leaves the configured workspace.");
        // Reject existing symlink/reparse-point components; this is a guard, not an OS sandbox.
        var current = Root;
        foreach (var part in relative.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, part);
            if (new FileInfo(current).LinkTarget is not null || new DirectoryInfo(current).LinkTarget is not null)
                throw new ArgumentException("Linked paths are not accepted.");
        }
        return full;
    }

    internal static void RequireWrite()
    {
        if (!AllowWrite) throw new InvalidOperationException("Restart the server with --allow-write to enable modifications.");
    }

    internal static async Task<string> Execute(string[] arguments, CancellationToken cancellationToken)
    {
        await Gate.WaitAsync(cancellationToken);
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromMinutes(2));
            var dll = Tool.EndsWith(".dll", StringComparison.OrdinalIgnoreCase);
            var start = new ProcessStartInfo(dll ? "dotnet" : Tool)
            {
                WorkingDirectory = Root, UseShellExecute = false,
                RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true,
                CreateNoWindow = true
            };
            if (dll) start.ArgumentList.Add(Tool);
            foreach (var argument in arguments) start.ArgumentList.Add(argument);
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start the tool.");
            process.StandardInput.Close();
            var stdout = Drain(process.StandardOutput, timeout.Token);
            var stderr = Drain(process.StandardError, timeout.Token);
            try
            {
                await process.WaitForExitAsync(timeout.Token);
                var output = await stdout;
                var error = await stderr;
                return JsonSerializer.Serialize(new { exitCode = process.ExitCode, stdout = output, stderr = error });
            }
            catch
            {
                try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) { }
                try { await Task.WhenAll(stdout, stderr); } catch (OperationCanceledException) { }
                throw;
            }
        }
        finally { Gate.Release(); }
    }

    private static async Task<string> Drain(StreamReader reader, CancellationToken token)
    {
        var text = new StringBuilder();
        var buffer = new char[4096];
        bool truncated = false;
        int count;
        while ((count = await reader.ReadAsync(buffer.AsMemory(), token)) != 0)
        {
            int keep = Math.Min(count, OutputLimit - text.Length);
            if (keep > 0) text.Append(buffer, 0, keep);
            truncated |= keep < count;
        }
        if (truncated) text.AppendLine("\n[output truncated]");
        return text.ToString();
    }
}

[McpServerToolType]
public static class DocumentationTools
{
    [McpServerTool(Name = "lizarddocs_check"), Description("Validate documentation sources and links in the configured project.")]
    public static Task<string> Check(CancellationToken cancellationToken) =>
        Cli.Execute(["check", "--root", Cli.Root], cancellationToken);

    [McpServerTool(Name = "lizarddocs_site_check"), Description("Validate existing generated documentation.")]
    public static Task<string> SiteCheck(CancellationToken cancellationToken) =>
        Cli.Execute(["site-check", "--root", Cli.Root], cancellationToken);

    [McpServerTool(Name = "lizarddocs_build"), Description("Generate the configured static website. Requires write permission.")]
    public static Task<string> Build(CancellationToken cancellationToken)
    {
        Cli.RequireWrite();
        return Cli.Execute(["build", "--root", Cli.Root], cancellationToken);
    }

    [McpServerTool(Name = "lizarddocs_package"), Description("Generate and package the configured static website. Requires write permission.")]
    public static Task<string> Package(CancellationToken cancellationToken)
    {
        Cli.RequireWrite();
        return Cli.Execute(["package", "--root", Cli.Root], cancellationToken);
    }

    [McpServerTool(Name = "lizarddocs_new"), Description("Create a documentation project in a workspace-relative directory.")]
    public static Task<string> New(string directory, string name, CancellationToken cancellationToken)
    {
        Cli.RequireWrite();
        return Cli.Execute(["new", Cli.PathInWorkspace(directory), "--name", name], cancellationToken);
    }

    [McpServerTool(Name = "lizarddocs_deploy_preview"), Description("Build and preview deployment without uploading files or reading credentials.")]
    public static Task<string> DeployPreview(CancellationToken cancellationToken)
    {
        Cli.RequireWrite();
        return Cli.Execute(["deploy", "--root", Cli.Root, "--dry-run"], cancellationToken);
    }

    [McpServerTool(Name = "lizarddocs_deploy"), Description("Publish the configured site using local private credentials. Requires server deployment permission and explicit confirmation.")]
    public static Task<string> Deploy(bool confirm, CancellationToken cancellationToken)
    {
        Cli.RequireWrite();
        if (!Cli.AllowDeploy || !confirm) throw new InvalidOperationException("Deployment requires --allow-deploy and explicit confirmation.");
        return Cli.Execute(["deploy", "--root", Cli.Root], cancellationToken);
    }
}
