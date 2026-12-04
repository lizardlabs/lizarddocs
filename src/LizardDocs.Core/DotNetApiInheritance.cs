using System.Text;
using System.Xml.Linq;

namespace LizardDocs;

public static partial class DotNetApiReference
{
    // Keep resolution inside the selected metadata model. XML alone cannot expand visibility.
    private static List<ApiType> ResolveInheritedComments(List<ApiType> types)
    {
        var byType = types.ToDictionary(t => t.Id, StringComparer.Ordinal);
        var declarations = types.SelectMany(t =>
            new[] { (Id: t.Id, Type: t, Member: (Member?)null, Comment: t.Comment) }
                .Concat(t.Members.Select(m => (Id: m.Id, Type: t, Member: (Member?)m, Comment: m.Comment))))
            .ToDictionary(d => d.Id, StringComparer.Ordinal);
        var resolved = new Dictionary<string, XElement?>(StringComparer.Ordinal);
        var visiting = new HashSet<string>(StringComparer.Ordinal);

        string? FindImplicit(ApiType type, Member? member)
        {
            if (member is null)
            {
                if (type.BaseType is { } parent && declarations.TryGetValue(parent, out var baseDecl) && baseDecl.Comment is not null)
                    return parent;
                var interfaces = type.Interfaces.Where(id => declarations.TryGetValue(id, out var d) && d.Comment is not null)
                    .Distinct(StringComparer.Ordinal).ToArray();
                return interfaces.Length == 1 ? interfaces[0] : null;
            }
            if (!member.OverridesBaseMethod || type.Name.Contains('`')) return null;
            // Matching signatures without generic substitution is safe for ordinary non-generic overrides.
            var suffix = member.Id[(2 + type.Name.Length)..];
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var next = type.BaseType;
            while (next is not null && seen.Add(next) && byType.TryGetValue(next, out var parentType))
            {
                if (parentType.Name.Contains('`')) return null;
                var id = "M:" + parentType.Name + suffix;
                if (declarations.ContainsKey(id)) return id;
                next = parentType.BaseType;
            }
            return null;
        }

        XElement? Resolve(string id, int depth)
        {
            if (resolved.TryGetValue(id, out var existing)) return existing;
            if (!declarations.TryGetValue(id, out var declaration) || declaration.Comment is not { } original)
                return null;
            // Bound recursion even for malformed or unusually long chains.
            if (depth >= 64 || !visiting.Add(id)) return null;
            try
            {
                var copy = new XElement(original);
                var inherits = copy.Elements("inheritdoc").ToArray();
                if (inherits.Length != 1 || inherits[0].Attribute("path") is not null)
                    return resolved[id] = copy;
                var directive = inherits[0];
                var target = (string?)directive.Attribute("cref") ?? FindImplicit(declaration.Type, declaration.Member);
                if (target is null || !declarations.ContainsKey(target)) return resolved[id] = copy;
                var source = Resolve(target, depth + 1);
                if (source is null || source.Elements("inheritdoc").Any())
                    return resolved[id] = copy;

                var sections = source.Elements().Where(e => e.Name.NamespaceName.Length == 0 &&
                    e.Name.LocalName is "summary" or "remarks" or "param" or "typeparam" or
                    "returns" or "value" or "exception" or "example" or "seealso").ToArray();
                if (sections.Length == 0) return resolved[id] = copy;
                // Preserve local documentation. Key repeatable sections by their name or referenced member.
                static string Key(XElement e) => e.Name.LocalName + "|" +
                    ((string?)e.Attribute("name") ?? (string?)e.Attribute("cref") ??
                    (string?)e.Attribute("href") ?? "");
                var localKeys = copy.Elements().Where(e => e != directive).Select(Key).ToHashSet(StringComparer.Ordinal);
                foreach (var section in sections)
                    if (!localKeys.Contains(Key(section))) copy.Add(new XElement(section));
                directive.ReplaceWith(new XElement("lizarddocs-inherited-from", new XAttribute("cref", target)));
                return resolved[id] = copy;
            }
            finally { visiting.Remove(id); }
        }

        return types.Select(t => t with
        {
            Comment = Resolve(t.Id, 0),
            Members = t.Members.Select(m => m with { Comment = Resolve(m.Id, 0) }).ToList()
        }).ToList();
    }

    // This intentionally lists declarations, rather than guessing the exact inherited C# surface.
    private static void WriteAncestorMembers(StringBuilder output, ApiType type, List<ApiType> types,
        Func<string, string?> link, int sectionLevel)
    {
        var lookup = types.ToDictionary(t => t.Id, StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal) { type.Id };
        var ancestors = new List<ApiType>();
        var pending = new Queue<string>();
        void Enqueue(ApiType current)
        {
            if (current.BaseType is { } parent) pending.Enqueue(parent);
            foreach (var iface in current.Interfaces) pending.Enqueue(iface);
        }
        Enqueue(type);
        while (pending.TryDequeue(out var id))
        {
            if (!seen.Add(id) || !lookup.TryGetValue(id, out var ancestor)) continue;
            ancestors.Add(ancestor);
            Enqueue(ancestor);
        }

        string Linked(string id, string label) => link(id) is { } href
            ? "<a href=\"" + E(href) + "\">" + E(label) + "</a>" : E(label);
        var groups = ancestors.Select(a => (Type: a, Members: a.Members
            .Where(m => !m.Id.Contains(".#ctor", StringComparison.Ordinal) &&
                !m.Signature.StartsWith("private ", StringComparison.Ordinal))
            .OrderBy(m => m.Name, StringComparer.Ordinal).ThenBy(m => m.Id, StringComparer.Ordinal).ToArray()))
            .Where(g => g.Members.Length != 0).ToArray();
        if (groups.Length == 0) return;
        output.Append("<h").Append(sectionLevel).Append(" id=\"").Append(Anchor(type.Id + ":ancestor-api"))
            .Append("\">Ancestor API declarations</h").Append(sectionLevel).Append(">\n\n");
        output.Append("<p>Members declared on documented base types and interfaces. Signatures are shown at their declaration; this is not an exact list of callable inherited members.</p>\n\n");
        foreach (var group in groups)
        {
            output.Append("<p><strong>").Append(Linked(group.Type.Id, group.Type.DisplayName)).Append("</strong></p>\n\n<ul>");
            foreach (var member in group.Members)
                output.Append("<li>").Append(Linked(member.Id, member.Signature)).Append("</li>");
            output.Append("</ul>\n\n");
        }
    }
}
