namespace LizardDocs;

public static class ThemeAssets
{
    public const string DirectoryName = "assets/lizarddocs";
    public static IReadOnlyList<string> Files { get; } = new[] { "site.css", "hallmark.css", "code.css", "site.js", "search.js", "theme.js", "integrations.js" };
    public static IReadOnlyList<string> StylesFor(string template) => template switch
    {
        "classic" => new[] { DirectoryName + "/code.css", DirectoryName + "/site.css" },
        "hallmark" => new[] { DirectoryName + "/hallmark.css" },
        _ => throw new InvalidDataException("Unknown template: " + template + ". Choose classic or hallmark.")
    };
    public static bool IsBuiltIn(string path) => Files.Any(file => path == DirectoryName + "/" + file);
    public static string Read(string file)
    {
        if (!Files.Contains(file)) throw new ArgumentException("Unknown theme asset: " + file);
        using var stream = typeof(ThemeAssets).Assembly.GetManifestResourceStream("LizardDocs.Core.Assets." + file) ?? throw new InvalidDataException("Theme asset missing: " + file);
        using var reader = new StreamReader(stream); return reader.ReadToEnd();
    }
    internal static void Write(string output)
    {
        var directory = Path.Combine(output, DirectoryName); System.IO.Directory.CreateDirectory(directory);
        foreach (var file in Files) File.WriteAllText(Path.Combine(directory, file), Read(file));
    }
}
