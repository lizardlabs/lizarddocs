using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using YamlDotNet.RepresentationModel;

namespace LizardDocs;

/// <summary>Optional static social share links. Disabled by default.</summary>
public sealed record SocialShareOptions
{
    public bool Enabled { get; init; }
    public IReadOnlyList<string> Networks { get; init; } = ["x", "linkedin", "facebook", "reddit", "bluesky"];
    public IReadOnlyList<string> Hashtags { get; init; } = [];
}

internal static class SiteSharing
{
    private static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["x"] = "X", ["linkedin"] = "LinkedIn", ["facebook"] = "Facebook",
        ["reddit"] = "Reddit", ["bluesky"] = "Bluesky", ["hackernews"] = "Hacker News"
    };

    internal static SocialShareOptions Parse(YamlMappingNode mapping)
    {
        var defaults = new SocialShareOptions();
        if (!mapping.Children.TryGetValue(new YamlScalarNode("social_share"), out var node)) return defaults;
        if (node is not YamlMappingNode settings) throw new InvalidDataException("social_share must be a mapping");
        foreach (var key in settings.Children.Keys)
            if (key is not YamlScalarNode { Value: "enabled" or "networks" or "hashtags" })
                throw new InvalidDataException("Unknown social_share field: " + key);
        var enabled = false;
        if (settings.Children.TryGetValue(new YamlScalarNode("enabled"), out var enableNode) &&
            (enableNode is not YamlScalarNode scalar || !bool.TryParse(scalar.Value, out enabled)))
            throw new InvalidDataException("social_share.enabled must be true or false");
        string[] List(string key, IReadOnlyList<string> fallback)
        {
            if (!settings.Children.TryGetValue(new YamlScalarNode(key), out var value)) return fallback.ToArray();
            if (value is not YamlSequenceNode sequence) throw new InvalidDataException("social_share." + key + " must be a list");
            return sequence.Children.Select(item => item is YamlScalarNode { Value: { Length: > 0 } text }
                ? text.Trim() : throw new InvalidDataException("Invalid social_share." + key + " entry")).ToArray();
        }
        var networks = List("networks", defaults.Networks).Select(s => s.ToLowerInvariant()).ToArray();
        if (networks.Any(n => !Labels.ContainsKey(n)) || networks.Distinct(StringComparer.Ordinal).Count() != networks.Length)
            throw new InvalidDataException("social_share.networks must contain unique supported names: " + string.Join(", ", Labels.Keys));
        var hashtags = List("hashtags", defaults.Hashtags).Select(s => s.StartsWith('#') ? s[1..] : s).ToArray();
        if (hashtags.Any(tag => !Regex.IsMatch(tag, @"\A[\p{L}\p{M}\p{Nd}_]{1,64}\z")))
            throw new InvalidDataException("social_share.hashtags require 1-64 letters, digits, combining marks or underscores");
        return new() { Enabled = enabled, Networks = networks,
            Hashtags = hashtags.Distinct(StringComparer.OrdinalIgnoreCase).ToArray() };
    }

    internal static string Render(SiteConfiguration config, string? source, string title)
    {
        var options = config.SocialShare;
        if (!options.Enabled || source is null || config.SiteUrl.Length == 0 || options.Networks.Count == 0) return "";
        var url = SiteMetadata.PageUrl(config.SiteUrl, source);
        var text = Regex.Replace(SiteMetadata.PageTitle(config, source, title), @"\s+", " ").Trim();
        string Q(string value) => Uri.EscapeDataString(value);
        string E(string value) => WebUtility.HtmlEncode(value);
        var hashtags = options.Hashtags.Count == 0 ? "" : "&hashtags=" + Q(string.Join(',', options.Hashtags));
        var composedText = text + " " + url + (options.Hashtags.Count == 0 ? "" :
            "\n\n" + string.Join(' ', options.Hashtags.Select(tag => "#" + tag)));
        var html = new StringBuilder("<nav class=\"page-share\" aria-label=\"Share this page\"><span class=\"page-share-label\">Share this page:</span>");
        foreach (var network in options.Networks)
        {
            var href = network switch
            {
                "x" => "https://x.com/intent/tweet?text=" + Q(text) + "&url=" + Q(url) + hashtags,
                "linkedin" => "https://www.linkedin.com/sharing/share-offsite/?url=" + Q(url),
                "facebook" => "https://www.facebook.com/sharer/sharer.php?u=" + Q(url),
                "reddit" => "https://www.reddit.com/submit?url=" + Q(url) + "&title=" + Q(text),
                "bluesky" => "https://bsky.app/intent/compose?text=" + Q(composedText),
                "hackernews" => "https://news.ycombinator.com/submitlink?u=" + Q(url) + "&t=" + Q(text),
                _ => throw new InvalidDataException("Unsupported social share network: " + network)
            };
            var label = Labels[network];
            html.Append("<a href=\"").Append(E(href)).Append("\" target=\"_blank\" rel=\"noopener noreferrer\" referrerpolicy=\"no-referrer\" aria-label=\"Share on ")
                .Append(E(label)).Append(" (opens in a new tab)\">").Append(E(label)).Append("</a>");
        }
        return html.Append("</nav>").ToString();
    }
}
