using System.Reflection.Metadata;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LizardDocs;

public static partial class DotNetApiReference
{
    // Decode a generic instantiation using the definition name rather than its constructed arguments.
    // Only same-assembly definitions are linked; external references are displayed as text.
    private static string? RelationId(MetadataReader md, TypeNames provider, EntityHandle handle)
    {
        if (handle.IsNil) return null;
        var name = handle.Kind switch
        {
            HandleKind.TypeDefinition => provider.GetTypeFromDefinition(md, (TypeDefinitionHandle)handle, 0),
            HandleKind.TypeReference => provider.GetTypeFromReference(md, (TypeReferenceHandle)handle, 0),
            HandleKind.TypeSpecification => provider.GetTypeFromSpecification(md, null, (TypeSpecificationHandle)handle, 0),
            _ => null
        };
        if (name is null) return null;
        // The signature provider emits balanced {arguments}. Restore each definition's generic arity.
        var result = new StringBuilder();
        for (var i = 0; i < name.Length; i++)
        {
            if (name[i] != '{') { result.Append(name[i]); continue; }
            var depth = 1; var arity = 1;
            while (++i < name.Length && depth > 0)
            {
                if (name[i] == '{') depth++;
                else if (name[i] == '}') depth--;
                else if (name[i] == ',' && depth == 1) arity++;
                if (depth == 0) break;
            }
            result.Append('`').Append(arity);
        }
        return "T:" + result;
    }

    private sealed record Relation(string Id, string Role, bool Incoming, bool Interface);
    private static void WriteRelationships(StringBuilder output, ApiType type, List<ApiType> types, Func<string, string?> link)
    {
        var lookup = types.ToDictionary(t => t.Id, StringComparer.Ordinal);
        var relations = new List<Relation>();
        if (type.BaseType is { } parent) relations.Add(new(parent, "Base type", false, false));
        foreach (var iface in type.Interfaces) relations.Add(new(iface, type.IsInterface ? "Base interface" : "Implemented interface", false, !type.IsInterface));
        foreach (var child in types.Where(t => t.BaseType == type.Id).OrderBy(t => t.Name, StringComparer.Ordinal))
            relations.Add(new(child.Id, "Direct derived type", true, false));
        foreach (var child in types.Where(t => t.Interfaces.Contains(type.Id, StringComparer.Ordinal)).OrderBy(t => t.Name, StringComparer.Ordinal))
            relations.Add(new(child.Id, child.IsInterface ? "Derived interface" : "Implementing type", true, !child.IsInterface));
        if (relations.Count == 0) return;
        string Name(string id) => lookup.TryGetValue(id, out var t) ? t.DisplayName : id[2..];
        string Link(string id) => link(id) is { } href ? "<a href=\"" + E(href) + "\">" + E(Name(id)) + "</a>" : "<code>" + E(Name(id)) + "</code>";
        output.Append("<h2 id=\"").Append(Anchor(type.Id + ":relationships")).Append("\">Type relationships</h2>\n\n");
        output.Append("<p>Relationships from inspected CLR metadata. Generic arguments are reduced to their type definitions. External types are not expanded.</p>\n\n");
        foreach (var group in relations.GroupBy(r => r.Role))
        {
            output.Append("<p><strong>").Append(E(group.Key)).Append("</strong></p>\n\n<ul>");
            foreach (var item in group) output.Append("<li>").Append(Link(item.Id)).Append("</li>");
            output.Append("</ul>\n\n");
        }
        // Reverse closure, including derived classes inheriting an implementation and interface hierarchies.
        var direct = relations.Where(r => r.Incoming).Select(r => r.Id).ToHashSet(StringComparer.Ordinal);
        var visited = new HashSet<string>(StringComparer.Ordinal) { type.Id };
        var queue = new Queue<string>(); queue.Enqueue(type.Id);
        while (queue.TryDequeue(out var current))
            foreach (var child in types.Where(t => t.BaseType == current || t.Interfaces.Contains(current, StringComparer.Ordinal)))
                if (visited.Add(child.Id)) queue.Enqueue(child.Id);
        var indirect = visited.Where(id => id != type.Id && !direct.Contains(id)).Order(StringComparer.Ordinal).ToArray();
        if (indirect.Length > 0)
        {
            output.Append("<p><strong>Indirect descendants or implementations</strong></p>\n\n<ul>");
            foreach (var id in indirect) output.Append("<li>").Append(Link(id)).Append("</li>");
            output.Append("</ul>\n\n");
        }

        // A native SVG preview keeps the static site usable offline and without JavaScript.
        // Mermaid source is provided alongside it for editing/export in any Mermaid renderer.
        var shown = relations.Where(r => !r.Incoming).Take(8).Concat(relations.Where(r => r.Incoming).Take(8)).ToArray();
        var upper = shown.Where(r => !r.Incoming).ToArray();
        var lower = shown.Where(r => r.Incoming).ToArray();
        var rows = Math.Max(1, Math.Max(upper.Length, lower.Length));
        var height = Math.Max(140, rows * 62 + 24);
        var center = height / 2;
        output.Append("<p>Left: base types and interfaces. Right: derived or implementing types. Dashed connectors indicate interface implementation.</p>\n\n");
        output.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" role=\"img\" aria-label=\"Type relationship diagram\" viewBox=\"0 0 900 ")
            .Append(height).Append("\" width=\"100%\" style=\"max-width:900px;height:auto;color:inherit\">");
        void Box(int x, int y, string id)
        {
            var label = Name(id).Split('.').Last();
            if (label.Length > 28) label = label[..25] + "…";
            output.Append("<g><title>").Append(E(Name(id))).Append("</title><rect x=\"").Append(x).Append("\" y=\"").Append(y - 22)
                .Append("\" width=\"250\" height=\"44\" rx=\"5\" fill=\"currentColor\" fill-opacity=\".06\" stroke=\"currentColor\" stroke-opacity=\".5\"/>")
                .Append("<text x=\"").Append(x + 125).Append("\" y=\"").Append(y + 4)
                .Append("\" font-size=\"14\" text-anchor=\"middle\" fill=\"currentColor\">").Append(E(label)).Append("</text></g>");
        }
        void Side(Relation[] items, bool incoming)
        {
            for (var i = 0; i < items.Length; i++)
            {
                var y = (height - (items.Length - 1) * 62) / 2 + i * 62;
                var left = incoming ? 642 : 258;
                var right = incoming ? 575 : 325;
                output.Append("<path d=\"M").Append(left).Append(' ').Append(y).Append(" H").Append((left + right) / 2)
                    .Append(" V").Append(center).Append(" H").Append(right)
                    .Append("\" fill=\"none\" stroke=\"currentColor\" stroke-opacity=\".6\"");
                if (items[i].Interface) output.Append(" stroke-dasharray=\"5 4\"");
                output.Append("/>");
                var tipX = incoming ? 575 : 258;
                var tipY = incoming ? center : y;
                output.Append("<path d=\"M").Append(tipX).Append(' ').Append(tipY)
                    .Append(" l12 -6 v12 z\" fill=\"var(--site-bg, white)\" stroke=\"currentColor\"/>");
                Box(incoming ? 642 : 8, y, items[i].Id);
            }
        }
        Side(upper, false); Side(lower, true); Box(325, center, type.Id);
        output.Append("</svg>\n\n");
        if (shown.Length < relations.Count) output.Append("<p>Diagram shows up to eight relationships on each side; the lists above are complete within the inspected assembly.</p>\n\n");
        var nodes = relations.Select(r => r.Id).Append(type.Id).Distinct(StringComparer.Ordinal).ToArray();
        var keys = nodes.Select((id, index) => (id, key: "T" + index)).ToDictionary(x => x.id, x => x.key, StringComparer.Ordinal);
        var mermaid = new StringBuilder("classDiagram\n");
        foreach (var id in nodes)
        {
            // Mermaid labels cannot contain arbitrary quotes or control syntax.
            var label = Regex.Replace(Name(id), @"[^A-Za-z0-9_., <>`]", "_").Replace("<", "~").Replace(">", "~");
            mermaid.Append("    class ").Append(keys[id]).Append("[\"").Append(label).Append("\"]\n");
        }
        foreach (var relation in relations)
        {
            var source = relation.Incoming ? keys[type.Id] : keys[relation.Id];
            var target = relation.Incoming ? keys[relation.Id] : keys[type.Id];
            mermaid.Append("    ").Append(source).Append(relation.Interface ? " <|.. " : " <|-- ").Append(target).Append('\n');
        }
        output.Append("<details><summary>Mermaid diagram source</summary><pre><code class=\"language-mermaid\">")
            .Append(E(mermaid.ToString()).Replace("\n", "&#10;")).Append("</code></pre></details>\n\n");
    }

    private static CheckResult GenerateSplit(string assembly, List<ApiType> types, string outputPath, int total, int missing)
    {
        var directory = Path.GetDirectoryName(outputPath)!;
        var prefix = Path.GetFileNameWithoutExtension(outputPath) + "-types";
        SitePaths.ValidateRelative(prefix);
        var typeDir = Path.Combine(directory, prefix);
        if (Directory.Exists(typeDir) && new DirectoryInfo(typeDir).LinkTarget is not null)
            throw new InvalidDataException("Generated type directory cannot be a symbolic link.");
        var manifestPath = Path.ChangeExtension(outputPath, ".pages.json");
        var ordered = types.OrderBy(t => t.Name, StringComparer.Ordinal).ToArray();
        string Filename(ApiType t) => Anchor(t.Id) + ".md";
        var files = ordered.ToDictionary(t => t.Id, t => Filename(t), StringComparer.Ordinal);
        var memberFiles = types.SelectMany(t => t.Members.Select(m => (m.Id, File: files[t.Id])))
            .ToDictionary(x => x.Id, x => x.File, StringComparer.Ordinal);
        var ids = files.Keys.Concat(memberFiles.Keys).ToHashSet(StringComparer.Ordinal);
        string? Link(string id, string? current = null)
        {
            var file = files.GetValueOrDefault(id) ?? memberFiles.GetValueOrDefault(id);
            return file is null ? null : (file == current ? "" : current is null ? prefix + "/" + file : file) + "#" + Anchor(id);
        }
        var index = new StringBuilder(Marker + "\n\n<h1>" + E(assembly) + " public API</h1>\n\n");
        index.Append("<p>").Append(types.Count).Append(" public types; ").Append(total).Append(" public methods and constructors; ")
            .Append(missing).Append(" without an explicit summary.</p>\n\n");
        var pages = new List<(string Path, string Content)>();
        foreach (var type in ordered)
        {
            var file = files[type.Id];
            index.Append("<p><a href=\"").Append(E(Link(type.Id)!)).Append("\">").Append(E(type.DisplayName)).Append("</a></p>\n\n");
            var page = new StringBuilder(Marker + "\n\n<h1 id=\"" + Anchor(type.Id) + "\">" + E(type.DisplayName) + "</h1>\n\n");
            page.Append("<p><a href=\"../").Append(E(Path.GetFileName(outputPath))).Append("\">API index</a></p>\n\n");
            WriteComment(page, type.Comment, ids, false, id => Link(id, file));
            WriteRelationships(page, type, types, id => Link(id, file));
            page.Append("<h2 id=\"methods\">Declared public methods and constructors</h2>\n\n");
            if (type.Members.Count == 0) page.Append("<p>No declared public methods or constructors.</p>\n\n");
            foreach (var member in type.Members.OrderBy(m => m.Name, StringComparer.Ordinal).ThenBy(m => m.Id, StringComparer.Ordinal))
            {
                page.Append("<h3 id=\"").Append(Anchor(member.Id)).Append("\">").Append(E(member.Signature)).Append("</h3>\n\n");
                WriteComment(page, member.Comment, ids, true, id => Link(id, file));
            }
            pages.Add((Path.Combine(typeDir, file), page.ToString()));
        }
        var manifest = JsonSerializer.Serialize(new
        {
            generator = "LizardDocs dotnet-api",
            pages = ordered.Select(t => new { title = t.DisplayName, source = prefix + "/" + files[t.Id] })
        }, new JsonSerializerOptions { WriteIndented = true });
        // Preflight all outputs before writing any file; do not replace unrelated files or symlinks.
        pages.Add((outputPath, index.ToString()));
        foreach (var page in pages)
        {
            if (new FileInfo(page.Path).LinkTarget is not null ||
                (File.Exists(page.Path) && File.ReadLines(page.Path).FirstOrDefault() != Marker))
                throw new InvalidDataException("Refusing to replace non-generated page: " + page.Path);
        }
        if (new FileInfo(manifestPath).LinkTarget is not null ||
            (File.Exists(manifestPath) && Data.LoadObject(manifestPath)["generator"]?.GetValue<string>() != "LizardDocs dotnet-api"))
            throw new InvalidDataException("Refusing to replace non-generated navigation manifest.");
        Directory.CreateDirectory(typeDir);
        foreach (var page in pages) WriteGenerated(page.Path, page.Content);
        WriteGenerated(manifestPath, manifest + "\n");
        return new($"Generated {types.Count} type pages, {total} public methods and constructors; {missing} missing summaries. Navigation: {manifestPath}", []);
    }

    private static void WriteGenerated(string path, string content)
    {
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { File.WriteAllText(temporary, content, new UTF8Encoding(false)); File.Move(temporary, path, true); }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
