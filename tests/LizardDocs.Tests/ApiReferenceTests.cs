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
        protected void ExtensionPoint() { }
        protected internal void SharedExtension() { }
        private protected void AssemblyExtension() { }
        protected int ExtensionProperty => 0;
        protected event EventHandler? ExtensionEvent { add { } remove { } }
        protected const int ExtensionField = 2;
        protected class ExtensionType { public void Extend() { } }
        private class PrivateNested { public void NestedMethod() { } }
        internal void Hidden() { }
        private void Private() { }
        public string Property { get; set; } = "";
        public T ReadOnly => default!;
        public int Restricted { get; private set; }
        public string InitOnly { get; init; } = "";
        public static int StaticProperty { get; set; }
        public T this[int index] => default!;
        public T this[string key] => default!;
        private int HiddenProperty => HiddenConstant;
        public event EventHandler? Changed { add { } remove { } }
        private event EventHandler? HiddenEvent { add { } remove { } }
        public static event EventHandler<T>? GenericChanged { add { } remove { } }
        public readonly int InstanceField = 0;
        public static readonly string StaticField = "";
        public const int Constant = 42;
        private const int HiddenConstant = 1;
    }
    public enum Choice { First, Second }
    public interface IBaseContract { int Count { get; } event EventHandler Changed; }
    public interface IChildContract : IBaseContract { }
    public class Parent<T> : IChildContract { public int Count => 0; public event EventHandler Changed { add { } remove { } } public void Start() { } }
    public class Child : Parent<int> { public void Stop() { } }
    public class Grandchild : Child { }
    internal class HiddenType { public void NotPublic() { } public class PublicNested { } }
    public interface IInheritedDocs { void Execute(); }
    public class DocumentedBase
    {
        public virtual int Compute(int value) => value;
        public virtual int Amount => 0;
        public event EventHandler? Notification { add { } remove { } }
        public void BaseOnly() { }
    }
    public class DocumentedChild : DocumentedBase, IInheritedDocs
    {
        public override int Compute(int value) => base.Compute(value);
        public override int Amount => 1;
        public void Execute() { }
        public int LocalOverride(int value) => value;
        public void CycleA() { }
        public void CycleB() { }
        public void UnsupportedPath() { }
        public void HiddenReference() { }
    }
    public class DocumentedGrandchild : DocumentedChild
    {
        public override int Compute(int value) => base.Compute(value);
    }
    internal interface IHiddenContract { }
    public class PublicContractImplementation : IHiddenContract { }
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
                <member name="P:ApiFixture.PublicMethods`1.Property"><summary>Property description. <see cref="E:ApiFixture.PublicMethods`1.Changed"/></summary><value>A text value.</value></member>
                <member name="P:ApiFixture.PublicMethods`1.Item(System.Int32)"><summary>Integer indexer.</summary><param name="index">Index.</param></member>
                <member name="P:ApiFixture.PublicMethods`1.Item(System.String)"><summary>String indexer.</summary><param name="key">Key.</param></member>
                <member name="E:ApiFixture.PublicMethods`1.Changed"><summary>Change notification.</summary></member>
                <member name="F:ApiFixture.PublicMethods`1.Constant"><summary>Constant description.</summary></member>
                <member name="F:ApiFixture.Choice.First"><summary>First choice.</summary></member>
                <member name="T:ApiFixture.DocumentedBase"><summary>Base contract documentation.</summary></member>
                <member name="T:ApiFixture.DocumentedChild"><inheritdoc/></member>
                <member name="M:ApiFixture.DocumentedBase.Compute(System.Int32)"><summary>Compute the result.</summary><param name="value">Input number.</param><returns>Computed result.</returns></member>
                <member name="M:ApiFixture.DocumentedChild.Compute(System.Int32)"><inheritdoc/><remarks>Child-specific remarks.</remarks></member>
                <member name="M:ApiFixture.DocumentedGrandchild.Compute(System.Int32)"><inheritdoc/></member>
                <member name="P:ApiFixture.DocumentedBase.Amount"><summary>Base amount.</summary><value>Numeric amount.</value></member>
                <member name="P:ApiFixture.DocumentedChild.Amount"><inheritdoc cref="P:ApiFixture.DocumentedBase.Amount"/><summary>Child amount.</summary></member>
                <member name="M:ApiFixture.IInheritedDocs.Execute"><summary>Execute contract.</summary></member>
                <member name="M:ApiFixture.DocumentedChild.Execute"><inheritdoc cref="M:ApiFixture.IInheritedDocs.Execute"/></member>
                <member name="M:ApiFixture.DocumentedChild.LocalOverride(System.Int32)"><inheritdoc cref="M:ApiFixture.DocumentedBase.Compute(System.Int32)"/><summary>Local description.</summary></member>
                <member name="M:ApiFixture.DocumentedChild.CycleA"><inheritdoc cref="M:ApiFixture.DocumentedChild.CycleB"/></member>
                <member name="M:ApiFixture.DocumentedChild.CycleB"><inheritdoc cref="M:ApiFixture.DocumentedChild.CycleA"/></member>
                <member name="M:ApiFixture.DocumentedChild.UnsupportedPath"><inheritdoc cref="M:ApiFixture.DocumentedBase.Compute(System.Int32)" path="summary"/></member>
                <member name="M:ApiFixture.HiddenType.NotPublic"><summary>Internal implementation detail.</summary></member>
                <member name="M:ApiFixture.DocumentedChild.HiddenReference"><inheritdoc cref="M:ApiFixture.HiddenType.NotPublic"/></member>
                </members></doc>
                """);
            var page = Path.Combine(dir, "reference.md");
            DotNetApiReference.Generate(assembly.Location, xml, page);
            var text = File.ReadAllText(page);
            if (!text.Contains("Load by number.") || !text.Contains("Load by text.") ||
                !text.Contains("Convert generic parameters.") || !text.Contains("Array and reference.") ||
                !text.Contains("Nested generic argument.") || !text.Contains("href=\"#api-") ||
                !text.Contains("No explicit summary documented.") || text.Contains("<script>bad</script>") ||
                text.Contains("NotPublic(") || text.Contains("Private(") || text.Contains("get_Property(") || text.Contains("add_Changed(") ||
                text.Contains("HiddenProperty") || text.Contains("HiddenEvent") || text.Contains("HiddenConstant") ||
                text.Contains("ExtensionPoint") || text.Contains("ExtensionProperty") || text.Contains("ExtensionEvent") ||
                text.Contains("ExtensionField") || text.Contains("IHiddenContract") || text.Contains("PublicNested") ||
                !text.Contains("Properties and indexers") || !text.Contains("Events") || !text.Contains("Fields and constants") ||
                !text.Contains("Property description.") || !text.Contains("A text value.") ||
                !text.Contains("Integer indexer.") || !text.Contains("String indexer.") ||
                !text.Contains("Change notification.") || !text.Contains("Constant description.") ||
                !text.Contains("First choice.") || !text.Contains("public int Restricted { get; private set; }") ||
                !text.Contains("public string InitOnly { get; init; }") ||
                !text.Contains("public static int StaticProperty { get; set; }") ||
                !text.Contains("public T Item[int index] { get; }") ||
                !text.Contains("public static readonly string StaticField") || text.Contains("value__"))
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
            var documentedChild = typePages.Select(File.ReadAllText).Single(s => s.Contains(">ApiFixture.DocumentedChild</h1>"));
            var documentedGrandchild = typePages.Select(File.ReadAllText).Single(s => s.Contains(">ApiFixture.DocumentedGrandchild</h1>"));
            if (!documentedChild.Contains("Base contract documentation.") ||
                !documentedChild.Contains("Compute the result.") || !documentedChild.Contains("Input number.") ||
                !documentedChild.Contains("Child-specific remarks.") || !documentedChild.Contains("Child amount.") ||
                !documentedChild.Contains("Numeric amount.") || !documentedChild.Contains("Execute contract.") ||
                !documentedChild.Contains("Local description.") || !documentedChild.Contains("Documentation inherited from") ||
                !documentedChild.Contains("Inherited documentation (not resolved)") ||
                !documentedChild.Contains("Ancestor API declarations") || !documentedChild.Contains("BaseOnly()") ||
                documentedChild.Contains("Internal implementation detail.") ||
                !documentedGrandchild.Contains("Compute the result.") || !documentedGrandchild.Contains("Child-specific remarks."))
                throw new Exception("Inherited documentation or ancestor references are incorrect.");
            File.AppendAllText(Path.Combine(splitProject, "lizarddocs.yml"),
                "  - API index: api.md\napi_navigation:\n  - api.pages.json\n");
            var splitBuild = SiteBuilder.Build(splitProject);
            if (splitBuild.Errors.Count != 0) throw new Exception(string.Join("\n", splitBuild.Errors));
            if (Directory.GetFiles(Path.Combine(splitProject, "site/api-types"), "*.html").Length != typePages.Length)
                throw new Exception("Not all API pages were published.");
            DotNetApiReference.Generate(assembly.Location, xml, page);
            if (File.ReadAllText(page) != text) throw new Exception("API output is not deterministic.");
            var protectedPage = Path.Combine(dir, "protected.md");
            DotNetApiReference.Generate(assembly.Location, xml, protectedPage, visibility: ApiVisibility.Protected);
            var protectedText = File.ReadAllText(protectedPage);
            if (!protectedText.Contains("protected void ExtensionPoint()") ||
                !protectedText.Contains("protected internal void SharedExtension()") ||
                !protectedText.Contains("protected int ExtensionProperty { get; }") ||
                !protectedText.Contains("protected event System.EventHandler ExtensionEvent") ||
                !protectedText.Contains("protected const int ExtensionField") ||
                !protectedText.Contains("ExtensionType") ||
                protectedText.Contains("AssemblyExtension") || protectedText.Contains("NotPublic(") ||
                protectedText.Contains("private void Private()") || protectedText.Contains("HiddenProperty"))
                throw new Exception("Incorrect protected visibility.");
            var allPage = Path.Combine(dir, "all.md");
            DotNetApiReference.Generate(assembly.Location, xml, allPage, visibility: ApiVisibility.All);
            var allText = File.ReadAllText(allPage);
            if (!allText.Contains("internal void Hidden()") || !allText.Contains("private void Private()") ||
                !allText.Contains("private protected void AssemblyExtension()") ||
                !allText.Contains("private int HiddenProperty") || !allText.Contains("private event System.EventHandler HiddenEvent") ||
                !allText.Contains("private const int HiddenConstant") || !allText.Contains("PublicNested") ||
                allText.Contains("k__BackingField") || allText.Contains("add_Changed("))
                throw new Exception("Incorrect all-member visibility.");
            DotNetApiReference.Generate(assembly.Location, xml, splitIndex, split: true, visibility: ApiVisibility.All);
            var manifest = Path.ChangeExtension(splitIndex, ".pages.json");
            if (!File.ReadAllText(manifest).Contains("HiddenType")) throw new Exception("Internal type missing from manifest.");
            DotNetApiReference.Generate(assembly.Location, xml, splitIndex, split: true);
            if (File.ReadAllText(manifest).Contains("HiddenType")) throw new Exception("Internal type remained in public manifest.");
            var rebuilt = SiteBuilder.Build(splitProject);
            if (rebuilt.Errors.Count != 0) throw new Exception(string.Join("\n", rebuilt.Errors));
            if (File.ReadAllText(Path.Combine(splitProject, "site/search/search_index.json")).Contains("HiddenType"))
                throw new Exception("Internal type remained in public search.");
            if (LizardDocs.Tool.Program.Main(["dotnet-api", assembly.Location, xml, allPage, "--visibility", "invalid"]) == 0 ||
                LizardDocs.Tool.Program.Main(["dotnet-api", assembly.Location, xml, allPage, "--visibility", "public", "--visibility", "all"]) == 0)
                throw new Exception("Invalid visibility option accepted.");
            File.WriteAllText(page, "# Hand-written");
            try { DotNetApiReference.Generate(assembly.Location, xml, page); throw new Exception("Overwrote hand-written content."); }
            catch (InvalidDataException) { }
            File.WriteAllText(xml, "<!DOCTYPE doc [<!ENTITY x SYSTEM 'file:///etc/passwd'>]><doc>&x;</doc>");
            try { DotNetApiReference.Generate(assembly.Location, xml, Path.Combine(dir, "unsafe.md")); throw new Exception("DTD accepted."); }
            catch (System.Xml.XmlException) { }
        });
    }
}
