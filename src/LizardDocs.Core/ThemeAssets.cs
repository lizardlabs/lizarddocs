namespace LizardDocs;

public static class ThemeAssets
{
    public const string DirectoryName = "assets/lizarddocs";
    public static IReadOnlyList<string> Files { get; } = new[] { "site.css", "hallmark.css", "cobalt.css", "terminal.css", "almanac.css", "console.css", "blueprint.css", "grid.css", "vantage.css", "lumen.css", "dusk.css", "studio.css", "brutal.css", "ink.css", "midnight.css", "coral.css", "sage.css", "harbor.css", "slate.css", "walnut.css", "orchid.css", "code.css", "site.js", "search.js", "theme.js", "integrations.js" };
    private static readonly IReadOnlyDictionary<string, string> Accents = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["classic"] = "#0f766e",
        ["hallmark"] = "#284b8c",
        ["cobalt"] = "#2457ba",
        ["terminal"] = "#256637",
        ["almanac"] = "#9a285a",
        ["console"] = "#925b12",
        ["blueprint"] = "#244b83",
        ["grid"] = "#293dac",
        ["vantage"] = "#4e6c18",
        ["lumen"] = "#49439e",
        ["dusk"] = "#4b58a1",
        ["studio"] = "#a34719",
        ["brutal"] = "#565c08",
        ["ink"] = "#08756f",
        ["midnight"] = "#226493",
        ["coral"] = "#a8493f",
        ["sage"] = "#286243",
        ["harbor"] = "#235b87",
        ["slate"] = "#414f60",
        ["walnut"] = "#79502e",
        ["orchid"] = "#634497"
    };
    public static IReadOnlyList<string> Templates { get; } = Array.AsReadOnly(Accents.Keys.ToArray());
    public static string DefaultAccent(string template) => Accents.TryGetValue(template, out var color) ? color
        : throw new InvalidDataException("Unknown template: " + template + ". Choose " + string.Join(", ", Templates) + ".");
    public static IReadOnlyList<string> StylesFor(string template)
    {
        _ = DefaultAccent(template);
        return template switch
        {
            "classic" => new[] { DirectoryName + "/code.css", DirectoryName + "/site.css" },
            "hallmark" => new[] { DirectoryName + "/hallmark.css" },
            _ => new[] { DirectoryName + "/hallmark.css", DirectoryName + "/" + template + ".css" }
        };
    }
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
