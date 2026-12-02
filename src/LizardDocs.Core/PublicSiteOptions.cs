using YamlDotNet.RepresentationModel;

namespace LizardDocs;

/// <summary>Optional site and page search/social metadata. Existing basic metadata is always generated.</summary>
public sealed record SeoPageOptions(string Title = "", string Description = "", bool NoIndex = false);
public sealed record SeoOptions
{
    public bool Indexable { get; init; } = true;
    public bool StructuredData { get; init; }
    public string Author { get; init; } = "";
    public string Publisher { get; init; } = "";
    public string SocialImage { get; init; } = "";
    public string SocialImageAlt { get; init; } = "";
    public string TwitterSite { get; init; } = "";
    public string Locale { get; init; } = "";
    public string GoogleVerification { get; init; } = "";
    public string BingVerification { get; init; } = "";
    public IReadOnlyDictionary<string, SeoPageOptions> Pages { get; init; } = new Dictionary<string, SeoPageOptions>(StringComparer.Ordinal);
    internal SeoPageOptions For(string? source) => source is not null && Pages.TryGetValue(source, out var value) ? value : new();
    internal bool ShouldIndex(string? source) => source is not null && Indexable && !For(source).NoIndex;
}

internal static class PublicSiteOptions
{
    private static YamlMappingNode? Section(YamlMappingNode node, string key) =>
        !node.Children.TryGetValue(new YamlScalarNode(key), out var value) ? null :
        value as YamlMappingNode ?? throw new InvalidDataException(key + " must be a mapping");

    private static string Field(YamlMappingNode node, string key, string fallback = "") =>
        !node.Children.TryGetValue(new YamlScalarNode(key), out var value) ? fallback :
        value is YamlScalarNode { Value: { } text } && !text.Any(char.IsControl) ? text :
        throw new InvalidDataException("Invalid setting: " + key);

    private static bool Flag(YamlMappingNode node, string key, bool fallback) =>
        bool.TryParse(Field(node, key, fallback ? "true" : "false"), out var value) ? value :
        throw new InvalidDataException(key + " must be true or false");

    private static void ValidateKeys(YamlMappingNode node, params string[] allowed)
    {
        foreach (var key in node.Children.Keys)
            if (key is not YamlScalarNode { Value: { } text } || !allowed.Contains(text, StringComparer.Ordinal))
                throw new InvalidDataException("Unknown public-site setting: " + key);
    }

    internal static IReadOnlyList<NavigationItem> LegalPages(YamlMappingNode root)
    {
        var node = Section(root, "legal_pages");
        if (node is null) return [];
        ValidateKeys(node, "cookies", "disclaimer", "terms", "privacy");
        var pages = new List<NavigationItem>();
        foreach (var (key, title) in new[] { ("cookies", "Cookies Policy"), ("disclaimer", "Website Disclaimer"),
            ("terms", "Terms and Conditions"), ("privacy", "Privacy Policy") })
        {
            var source = Field(node, key);
            if (source.Length == 0) continue;
            SitePaths.ValidateRelative(source);
            if (SitePaths.Internal(source) || !source.EndsWith(".md", StringComparison.Ordinal) ||
                SitePaths.Html(source) is "index.html" or "404.html")
                throw new InvalidDataException("Legal page must be a separate public Markdown file: " + source);
            pages.Add(new(title, source, []));
        }
        return pages;
    }

    internal static SeoOptions Seo(YamlMappingNode root)
    {
        var node = Section(root, "seo");
        if (node is null) return new();
        ValidateKeys(node, "indexable", "structured_data", "author", "publisher", "social_image", "social_image_alt",
            "twitter_site", "locale", "google_verification", "bing_verification", "pages");
        var image = Field(node, "social_image");
        if (image.Length > 0 && (!Uri.TryCreate(image, UriKind.Absolute, out var uri) ||
            uri.Scheme != "https" || uri.UserInfo.Length > 0))
            throw new InvalidDataException("seo.social_image must be an absolute HTTPS URL");
        var pages = new Dictionary<string, SeoPageOptions>(StringComparer.Ordinal);
        if (Section(node, "pages") is { } overrides)
            foreach (var pair in overrides.Children)
            {
                if (pair.Key is not YamlScalarNode { Value: { Length: > 0 } source } || pair.Value is not YamlMappingNode page)
                    throw new InvalidDataException("seo.pages requires Markdown paths and mappings");
                SitePaths.ValidateRelative(source);
                if (!source.EndsWith(".md", StringComparison.Ordinal)) throw new InvalidDataException("SEO override requires a Markdown path");
                ValidateKeys(page, "title", "description", "noindex");
                pages.Add(source, new(Field(page, "title"), Field(page, "description"), Flag(page, "noindex", false)));
            }
        return new()
        {
            Indexable = Flag(node, "indexable", true), StructuredData = Flag(node, "structured_data", false),
            Author = Field(node, "author"), Publisher = Field(node, "publisher"), SocialImage = image,
            SocialImageAlt = Field(node, "social_image_alt"), TwitterSite = Field(node, "twitter_site"),
            Locale = Field(node, "locale"), GoogleVerification = Field(node, "google_verification"),
            BingVerification = Field(node, "bing_verification"), Pages = pages
        };
    }
}
