using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LizardDocs;

public enum MissingPagePolicy { Keep, ArchiveStub, Delete }

internal sealed class PublishedPages
{
    internal const string DirectoryName = ".lizarddocs-deploy";
    private sealed record Manifest(int Version, string Account, Dictionary<string, string> Pages);
    private readonly string path;
    private readonly string account;
    internal Dictionary<string, string> Pages { get; }

    internal static string StatePath(string root, DeploymentConfiguration settings) =>
        Path.Combine(root, DirectoryName, Hash(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(
            new { Host = settings.Host.ToLowerInvariant(), settings.Port, settings.RemotePath, settings.UsernameEnvironment }))) + ".json");

    internal PublishedPages(string path, string? username)
    {
        this.path = path;
        var manifest = File.Exists(path) ? JsonSerializer.Deserialize<Manifest>(File.ReadAllText(path)) ??
            throw new InvalidDataException("Invalid deployment manifest") : null;
        if (manifest is not null && (manifest.Version != 1 || !IsDigest(manifest.Account) || manifest.Pages is null ||
            manifest.Pages.Any(pair => !IsPage(pair.Key) || !IsDigest(pair.Value)) ||
            manifest.Pages.Keys.Distinct(StringComparer.OrdinalIgnoreCase).Count() != manifest.Pages.Count))
            throw new InvalidDataException("Invalid deployment manifest; no remote pages were changed");
        account = username is null ? manifest?.Account ?? "" : Hash(Encoding.UTF8.GetBytes(username));
        if (manifest is not null && manifest.Account != account)
            throw new InvalidDataException("FTP account differs from the previous publish; use a separate deployment configuration with its own username environment variable");
        Pages = manifest is null ? new(StringComparer.OrdinalIgnoreCase) : new(manifest.Pages, StringComparer.OrdinalIgnoreCase);
    }

    internal void Save()
    {
        var pending = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try {
            File.WriteAllText(pending, JsonSerializer.Serialize(new Manifest(1, account, Pages)));
            File.Move(pending, path, overwrite: true);
        } finally { if (File.Exists(pending)) File.Delete(pending); }
    }

    internal static string Hash(Stream stream) => Convert.ToHexString(SHA256.HashData(stream));
    internal static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private static bool IsDigest(string? value) => value is { Length: 64 } && value.All(Uri.IsHexDigit);
    internal static bool IsPage(string path)
    {
        if (!path.EndsWith(".html", StringComparison.Ordinal) || path.Any(char.IsControl) || SitePaths.Internal(path) ||
            path.Equals("404.html", StringComparison.OrdinalIgnoreCase)) return false;
        try { SitePaths.ValidateRelative(path); return true; }
        catch (InvalidDataException) { return false; }
    }

    internal static byte[] ArchiveStub(string path, string? replacement)
    {
        var home = WebUtility.HtmlEncode(SitePaths.RelativeUrl(path, "index.html"));
        var moved = replacement is null ? "" :
            $"<p><a href=\"{WebUtility.HtmlEncode(SitePaths.RelativeUrl(path, replacement))}\">Go to the replacement page</a></p>";
        return Encoding.UTF8.GetBytes($"<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><meta name=\"robots\" content=\"noindex\"><title>Page no longer available</title></head><body><main><h1>Page no longer available</h1>{moved}<p><a href=\"{home}\">Go to the documentation home</a></p></main></body></html>");
    }
}
