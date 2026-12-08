using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using System.Text.Json;
using AngleSharp.Dom;

namespace LizardDocs;

internal static class SiteMetadata
{
    internal static string NormalizeUrl(string value)
    {
        if (value.Length == 0) return "";
        if (value.Any(char.IsWhiteSpace) || value.Contains('\\') ||
            !Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http") ||
            uri.UserInfo.Length > 0 || uri.Query.Length > 0 || uri.Fragment.Length > 0)
            throw new InvalidDataException("Site URL must be an absolute HTTP(S) address without credentials, query or fragment");
        return uri.AbsoluteUri.TrimEnd('/') + "/";
    }

    internal static string PageUrl(string siteUrl, string source) => new Uri(new Uri(siteUrl),
        string.Join('/', SitePaths.Route(source).Split('/').Select(Uri.EscapeDataString))).AbsoluteUri;

    internal static string PageTitle(SiteConfiguration config, string? source, string title)
    {
        var seoTitle = config.Seo.For(source).Title;
        return seoTitle.Length > 0 ? seoTitle : title == config.Title ? title + " documentation" : title + " — " + config.Title;
    }

    internal static string Head(SiteConfiguration config, string? source, string title, IDocument document)
    {
        string E(string value) => WebUtility.HtmlEncode(value);
        var pageTitle = PageTitle(config, source, title);
        // Only introductory prose belongs in a search snippet, never an example or a generated menu.
        var introduction = document.QuerySelectorAll("body > p").FirstOrDefault(paragraph =>
            paragraph.TextContent.Trim().Length >= 60)?.TextContent;
        var description = Regex.Replace(introduction ?? title + ". " + config.Description, @"\s+", " ").Trim();
        if (description.Length > 165)
        {
            var boundary = description.LastIndexOf(' ', 162, 45);
            description = description[..(boundary >= 0 ? boundary : 162)].TrimEnd() + "…";
        }
        var seo = config.Seo;
        var page = seo.For(source);
        if (page.Description.Length > 0) description = page.Description;
        var head = new StringBuilder($"<title>{E(pageTitle)}</title><meta name=\"description\" content=\"{E(description)}\">");
        head.Append($"<meta property=\"og:type\" content=\"website\"><meta property=\"og:site_name\" content=\"{E(config.Title)}\"><meta property=\"og:title\" content=\"{E(pageTitle)}\"><meta property=\"og:description\" content=\"{E(description)}\">");
        head.Append($"<meta name=\"twitter:card\" content=\"{(seo.SocialImage.Length > 0 ? "summary_large_image" : "summary")}\"><meta name=\"twitter:title\" content=\"{E(pageTitle)}\"><meta name=\"twitter:description\" content=\"{E(description)}\">");
        void Meta(string attribute, string name, string value)
        {
            if (value.Length > 0) head.Append($"<meta {attribute}=\"{name}\" content=\"{E(value)}\">");
        }
        Meta("name", "author", seo.Author);
        Meta("name", "publisher", seo.Publisher);
        Meta("property", "og:locale", seo.Locale);
        Meta("property", "og:image", seo.SocialImage);
        Meta("property", "og:image:alt", seo.SocialImage.Length > 0 ? seo.SocialImageAlt : "");
        Meta("name", "twitter:image", seo.SocialImage);
        Meta("name", "twitter:image:alt", seo.SocialImage.Length > 0 ? seo.SocialImageAlt : "");
        Meta("name", "twitter:site", seo.TwitterSite);
        if (source == "index.md")
        {
            Meta("name", "google-site-verification", seo.GoogleVerification);
            Meta("name", "msvalidate.01", seo.BingVerification);
        }
        if (!seo.ShouldIndex(source)) head.Append("<meta name=\"robots\" content=\"noindex\">");
        if (source is not null && config.SiteUrl.Length > 0)
        {
            var canonical = E(PageUrl(config.SiteUrl, source));
            head.Append($"<link rel=\"canonical\" href=\"{canonical}\"><meta property=\"og:url\" content=\"{canonical}\">");
            if (seo.StructuredData && seo.ShouldIndex(source))
            {
                var data = new Dictionary<string, object>
                {
                    ["@context"] = "https://schema.org",
                    ["@type"] = source == "index.md" ? "WebSite" : "WebPage",
                    ["name"] = source == "index.md" ? config.Title : pageTitle,
                    ["description"] = description,
                    ["url"] = PageUrl(config.SiteUrl, source),
                    ["inLanguage"] = config.Language
                };
                if (seo.Publisher.Length > 0)
                    data["publisher"] = new Dictionary<string, string> { ["@type"] = "Organization", ["name"] = seo.Publisher };
                if (source != "index.md")
                    data["isPartOf"] = new Dictionary<string, string> { ["@type"] = "WebSite", ["name"] = config.Title, ["url"] = config.SiteUrl };
                head.Append($"<script type=\"application/ld+json\">{JsonSerializer.Serialize(data)}</script>");
            }
        }
        return head.ToString();
    }

    internal static string Sitemap(SiteConfiguration config)
    {
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        return new XDocument(new XElement(ns + "urlset", config.Pages.Where(page => config.Seo.ShouldIndex(page.Source)).Select(page =>
            new XElement(ns + "url", new XElement(ns + "loc", PageUrl(config.SiteUrl, page.Source!)))))).ToString() + "\n";
    }
}
