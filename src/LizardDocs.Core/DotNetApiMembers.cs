using System.Reflection;
using System.Reflection.Metadata;
using System.Text;
using System.Xml.Linq;

namespace LizardDocs;

public static partial class DotNetApiReference
{
    private static IEnumerable<Member> ReadNonMethodMembers(MetadataReader md, TypeDefinition type,
        string fullName, TypeNames provider, string[] genericParameters, Dictionary<string, XElement> comments, ApiVisibility visibility)
    {
        string Display(string value) => DisplayType(value, genericParameters, []);
        Access? AccessOf(MethodDefinitionHandle handle) => handle.IsNil ? null :
            MethodAccess(md.GetMethodDefinition(handle).Attributes);
        bool VisibleAccessor(MethodDefinitionHandle handle) =>
            AccessOf(handle) is { } access && Included(access, visibility);
        MethodDefinitionHandle MainAccessor(MethodDefinitionHandle first, MethodDefinitionHandle second)
        {
            if (first.IsNil) return second;
            if (second.IsNil) return first;
            return (int)AccessOf(first)!.Value >= (int)AccessOf(second)!.Value ? first : second;
        }
        string Modifier(MethodDefinitionHandle handle) =>
            (md.GetMethodDefinition(handle).Attributes & MethodAttributes.Static) != 0 ? "static " : "";
        string Accessor(MethodDefinitionHandle handle, string keyword, Access overall)
        {
            if (AccessOf(handle) is not { } access) return "";
            return (access == overall ? "" : AccessLabel(access) + " ") + keyword + "; ";
        }

        foreach (var handle in type.GetProperties())
        {
            var property = md.GetPropertyDefinition(handle);
            var accessors = property.GetAccessors();
            if (!VisibleAccessor(accessors.Getter) && !VisibleAccessor(accessors.Setter)) continue;
            var name = md.GetString(property.Name);
            if (name.Contains('<')) continue;
            var signature = property.DecodeSignature(provider, (object?)null);
            var id = "P:" + fullName + "." + name.Replace('.', '#');
            if (signature.ParameterTypes.Length != 0)
                id += "(" + string.Join(",", signature.ParameterTypes) + ")";
            // The setter has index parameters followed by the assigned value.
            var methodHandle = MainAccessor(accessors.Getter, accessors.Setter);
            var overall = AccessOf(methodHandle)!.Value;
            var parameters = md.GetMethodDefinition(methodHandle).GetParameters().Select(md.GetParameter)
                .Where(p => p.SequenceNumber > 0).ToDictionary(p => (int)p.SequenceNumber);
            var indexParameters = signature.ParameterTypes.Select((p, index) =>
                Display(p) + " " + (parameters.TryGetValue(index + 1, out var parameter) && !parameter.Name.IsNil
                    ? md.GetString(parameter.Name) : "arg" + (index + 1)));
            var displayName = signature.ParameterTypes.Length == 0 ? name :
                name + "[" + string.Join(", ", indexParameters) + "]";
            var setter = !accessors.Setter.IsNil &&
                md.GetMethodDefinition(accessors.Setter).DecodeSignature(new TypeNames(true), (object?)null)
                    .ReturnType.EndsWith(" [init]", StringComparison.Ordinal) ? "init" : "set";
            var returnType = signature.ReturnType.EndsWith('@') ? "ref " + Display(signature.ReturnType.TrimEnd('@')) :
                Display(signature.ReturnType);
            var display = AccessLabel(overall) + " " + Modifier(methodHandle) + returnType + " " + displayName + " { " +
                Accessor(accessors.Getter, "get", overall) + Accessor(accessors.Setter, setter, overall) + "}";
            yield return new(id, name, display, comments.GetValueOrDefault(id));
        }

        foreach (var handle in type.GetEvents())
        {
            var ev = md.GetEventDefinition(handle);
            var accessors = ev.GetAccessors();
            if (!VisibleAccessor(accessors.Adder) && !VisibleAccessor(accessors.Remover)) continue;
            var name = md.GetString(ev.Name);
            if (name.Contains('<')) continue;
            var id = "E:" + fullName + "." + name.Replace('.', '#');
            var eventType = ev.Type.Kind switch
            {
                HandleKind.TypeDefinition => provider.GetTypeFromDefinition(md, (TypeDefinitionHandle)ev.Type, 0),
                HandleKind.TypeReference => provider.GetTypeFromReference(md, (TypeReferenceHandle)ev.Type, 0),
                HandleKind.TypeSpecification => provider.GetTypeFromSpecification(md, null, (TypeSpecificationHandle)ev.Type, 0),
                _ => throw new InvalidDataException("Unsupported event type metadata.")
            };
            var method = MainAccessor(accessors.Adder, accessors.Remover);
            var overall = AccessOf(method)!.Value;
            var display = AccessLabel(overall) + " " + Modifier(method) + "event " + Display(eventType) + " " + name;
            if (AccessOf(accessors.Adder) != overall || AccessOf(accessors.Remover) != overall)
                display += " { " + Accessor(accessors.Adder, "add", overall) + Accessor(accessors.Remover, "remove", overall) + "}";
            yield return new(id, name, display, comments.GetValueOrDefault(id));
        }

        foreach (var handle in type.GetFields())
        {
            var field = md.GetFieldDefinition(handle);
            var access = FieldAccess(field.Attributes);
            if (!Included(access, visibility)) continue;
            if ((field.Attributes & FieldAttributes.SpecialName) != 0 ||
                (field.Attributes & FieldAttributes.RTSpecialName) != 0) continue;
            var name = md.GetString(field.Name);
            if (name.Contains('<')) continue;
            // Field-like event storage is represented by its event, not as a second member.
            if (type.GetEvents().Any(h => md.GetString(md.GetEventDefinition(h).Name) == name)) continue;
            var id = "F:" + fullName + "." + name;
            var flags = field.Attributes;
            var modifier = (flags & FieldAttributes.Literal) != 0 ? "const " :
                ((flags & FieldAttributes.Static) != 0 ? "static " : "") +
                ((flags & FieldAttributes.InitOnly) != 0 ? "readonly " : "");
            var display = AccessLabel(access) + " " + modifier + Display(field.DecodeSignature(provider, (object?)null)) + " " + name;
            yield return new(id, name, display, comments.GetValueOrDefault(id));
        }
    }

    private static void WriteMembers(StringBuilder output, ApiType type, HashSet<string> ids,
        Func<string, string?>? links, int sectionLevel)
    {
        var groups = new (string Key, string Title, Func<Member, bool> Matches)[]
        {
            ("constructors", "Constructors", m => m.Id.StartsWith("M:", StringComparison.Ordinal) && m.Id.Contains(".#ctor", StringComparison.Ordinal)),
            ("methods", "Methods", m => m.Id.StartsWith("M:", StringComparison.Ordinal) && !m.Id.Contains(".#ctor", StringComparison.Ordinal)),
            ("properties", "Properties and indexers", m => m.Id.StartsWith("P:", StringComparison.Ordinal)),
            ("events", "Events", m => m.Id.StartsWith("E:", StringComparison.Ordinal)),
            ("fields", "Fields and constants", m => m.Id.StartsWith("F:", StringComparison.Ordinal))
        };
        if (type.Members.Count == 0) { output.Append("<p>No declared members at the selected visibility.</p>\n\n"); return; }
        foreach (var group in groups)
        {
            var members = type.Members.Where(group.Matches).OrderBy(m => m.Name, StringComparer.Ordinal)
                .ThenBy(m => m.Id, StringComparer.Ordinal).ToArray();
            if (members.Length == 0) continue;
            output.Append("<h").Append(sectionLevel).Append(" id=\"").Append(Anchor(type.Id + ":" + group.Key))
                .Append("\">").Append(group.Title).Append("</h").Append(sectionLevel).Append(">\n\n");
            foreach (var member in members)
            {
                output.Append("<h").Append(sectionLevel + 1).Append(" id=\"").Append(Anchor(member.Id))
                    .Append("\">").Append(E(member.Signature)).Append("</h").Append(sectionLevel + 1).Append(">\n\n");
                WriteComment(output, member.Comment, ids, true, links);
            }
        }
    }
}
