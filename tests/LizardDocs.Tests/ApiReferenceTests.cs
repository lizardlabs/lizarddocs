using LizardDocs;

namespace ApiFixture
{
    public class PublicMethods<T>
    {
        public PublicMethods() { }
        public void Load(int id) { }
        public void Load(string id) { }
        public U Convert<U>(T value, U other) => other;
        public void Arrays(int[] values, ref T item) { }
        public void Nested(System.Collections.Generic.Dictionary<string, T> values) { }
        internal void Hidden() { }
        private void Private() { }
        public string Property { get; set; } = "";
    }
    public interface IBaseContract { }
    public interface IChildContract : IBaseContract { }
    public class Parent<T> : IChildContract { public void Start() { } }
    public class Child : Parent<int> { public void Stop() { } }
    public class Grandchild : Child { }
    internal class HiddenType { public void NotPublic() { } }
}

internal static class ApiReferenceTests
{
    public static void Run(string temporary, Action<string, Action> test)
    {
        test("metadata API reference matches overloads and excludes nonpublic members", () => {
            var dir = Path.Combine(temporary, "api");
            Directory.CreateDirectory(dir);
            var xml = Path.Combine(dir, "fixture.xml");
            var assembly = typeof(ApiFixture.PublicMethods<>).Assembly;
            var name = assembly.GetName().Name;
            File.WriteAllText(xml, $$"""
                <doc><assembly><name>{{name}}</name></assembly><members>
                <member name="M:ApiFixture.PublicMethods`1.Load(System.Int32)"><summary>Load by number. <see cref="M:ApiFixture.PublicMethods`1.Load(System.String)"/></summary></member>
                <member name="M:ApiFixture.PublicMethods`1.Load(System.String)"><summary>Load by text. &lt;script&gt;bad&lt;/script&gt;</summary></member>
                <member name="M:ApiFixture.PublicMethods`1.Convert``1(`0,``0)"><summary>Convert generic parameters.</summary></member>
                <member name="M:ApiFixture.PublicMethods`1.Arrays(System.Int32[],`0@)"><summary>Array and reference.</summary></member>
                <member name="M:ApiFixture.PublicMethods`1.Nested(System.Collections.Generic.Dictionary{System.String,`0})"><summary>Nested generic argument.</summary></member>
                </members></doc>
                """);
            var page = Path.Combine(dir, "reference.md");
            DotNetApiReference.Generate(assembly.Location, xml, page);
            var text = File.ReadAllText(page);
            if (!text.Contains("Load by number.") || !text.Contains("Load by text.") ||
                !text.Contains("Convert generic parameters.") || !text.Contains("Array and reference.") ||
                !text.Contains("Nested generic argument.") || !text.Contains("href=\"#api-") ||
                !text.Contains("No explicit summary documented.") || text.Contains("<script>bad</script>") ||
                text.Contains("NotPublic(") || text.Contains("Private(") || text.Contains("get_Property("))
                throw new Exception("API reference did not match metadata and XML.");
            var markdown = new MarkdownPage(text);
            if (markdown.Errors.Count != 0 || !markdown.Html.Contains("<h3 id=")) throw new Exception("Invalid generated Markdown.");
            var siteProject = Path.Combine(dir, "site-project");
            SiteInitializer.Create(siteProject, "API fixture");
            File.Copy(page, Path.Combine(siteProject, "docs/reference.md"));
            File.AppendAllText(Path.Combine(siteProject, "lizarddocs.yml"), "  - API reference: reference.md\n");
            var built = SiteBuilder.Build(siteProject);
            if (built.Errors.Count != 0) throw new Exception(string.Join("\n", built.Errors));
            var site = Path.Combine(siteProject, "site");
            if (!File.Exists(Path.Combine(site, "reference.html")) ||
                !File.ReadAllText(Path.Combine(site, "search/search_index.json")).Contains("Load by number."))
                throw new Exception("API reference missing from site or search.");
            var splitProject = Path.Combine(dir, "split-site");
            SiteInitializer.Create(splitProject, "Split API");
            var splitIndex = Path.Combine(splitProject, "docs/api.md");
            DotNetApiReference.Generate(assembly.Location, xml, splitIndex, split: true);
            var typePages = Directory.GetFiles(Path.Combine(splitProject, "docs/api-types"), "*.md");
            var parent = typePages.Select(File.ReadAllText).Single(s => s.Contains(">ApiFixture.Parent&lt;T&gt;</h1>"));
            var iface = typePages.Select(File.ReadAllText).Single(s => s.Contains(">ApiFixture.IBaseContract</h1>"));
            if (!parent.Contains("Direct derived type") || !parent.Contains("ApiFixture.Child") ||
                !parent.Contains("ApiFixture.Grandchild") || !parent.Contains("Mermaid diagram source") ||
                !iface.Contains("ApiFixture.IChildContract") || !iface.Contains("ApiFixture.Grandchild"))
                throw new Exception("Missing reverse or indirect type relationships.");
            File.AppendAllText(Path.Combine(splitProject, "lizarddocs.yml"),
                "  - API index: api.md\napi_navigation:\n  - api.pages.json\n");
            var splitBuild = SiteBuilder.Build(splitProject);
            if (splitBuild.Errors.Count != 0) throw new Exception(string.Join("\n", splitBuild.Errors));
            if (Directory.GetFiles(Path.Combine(splitProject, "site/api-types"), "*.html").Length != typePages.Length)
                throw new Exception("Not all API pages were published.");
            DotNetApiReference.Generate(assembly.Location, xml, page);
            if (File.ReadAllText(page) != text) throw new Exception("API output is not deterministic.");
            File.WriteAllText(page, "# Hand-written");
            try { DotNetApiReference.Generate(assembly.Location, xml, page); throw new Exception("Overwrote hand-written content."); }
            catch (InvalidDataException) { }
            File.WriteAllText(xml, "<!DOCTYPE doc [<!ENTITY x SYSTEM 'file:///etc/passwd'>]><doc>&x;</doc>");
            try { DotNetApiReference.Generate(assembly.Location, xml, Path.Combine(dir, "unsafe.md")); throw new Exception("DTD accepted."); }
            catch (System.Xml.XmlException) { }
        });
    }
}
