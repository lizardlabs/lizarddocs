using System.Reflection;
using System.Reflection.Metadata;

namespace LizardDocs;

/// <summary>Controls which declarations appear in an API reference.</summary>
public enum ApiVisibility
{
    /// <summary>Publicly accessible types and public members.</summary>
    Public,
    /// <summary>Public members plus protected and protected-internal extension points.</summary>
    Protected,
    /// <summary>All source-level accessibilities; intended for internal documentation.</summary>
    All
}

public static partial class DotNetApiReference
{
    // Order is used to select the more accessible property or event accessor.
    private enum Access { Private, PrivateProtected, Internal, Protected, ProtectedInternal, Public }

    private static Access MethodAccess(MethodAttributes attributes) =>
        (attributes & MethodAttributes.MemberAccessMask) switch
        {
            MethodAttributes.Public => Access.Public,
            MethodAttributes.Family => Access.Protected,
            MethodAttributes.FamORAssem => Access.ProtectedInternal,
            MethodAttributes.FamANDAssem => Access.PrivateProtected,
            MethodAttributes.Assembly => Access.Internal,
            _ => Access.Private
        };

    private static Access FieldAccess(FieldAttributes attributes) =>
        (attributes & FieldAttributes.FieldAccessMask) switch
        {
            FieldAttributes.Public => Access.Public,
            FieldAttributes.Family => Access.Protected,
            FieldAttributes.FamORAssem => Access.ProtectedInternal,
            FieldAttributes.FamANDAssem => Access.PrivateProtected,
            FieldAttributes.Assembly => Access.Internal,
            _ => Access.Private
        };

    private static Access TypeAccess(TypeAttributes attributes) =>
        (attributes & TypeAttributes.VisibilityMask) switch
        {
            TypeAttributes.Public or TypeAttributes.NestedPublic => Access.Public,
            TypeAttributes.NestedFamily => Access.Protected,
            TypeAttributes.NestedFamORAssem => Access.ProtectedInternal,
            TypeAttributes.NestedFamANDAssem => Access.PrivateProtected,
            TypeAttributes.NotPublic or TypeAttributes.NestedAssembly => Access.Internal,
            _ => Access.Private
        };

    private static bool Included(Access access, ApiVisibility visibility) => visibility switch
    {
        ApiVisibility.Public => access == Access.Public,
        ApiVisibility.Protected => access is Access.Public or Access.Protected or Access.ProtectedInternal,
        ApiVisibility.All => true,
        _ => false
    };

    private static string AccessLabel(Access access) => access switch
    {
        Access.Public => "public",
        Access.Protected => "protected",
        Access.ProtectedInternal => "protected internal",
        Access.PrivateProtected => "private protected",
        Access.Internal => "internal",
        _ => "private"
    };

    private static string VisibilityLabel(ApiVisibility visibility) => visibility switch
    {
        ApiVisibility.Public => "public only",
        ApiVisibility.Protected => "public and protected extension points",
        _ => "all accessibilities (internal documentation)"
    };

    private static bool Visible(MetadataReader reader, TypeDefinitionHandle handle, ApiVisibility visibility)
    {
        var type = reader.GetTypeDefinition(handle);
        var name = reader.GetString(type.Name);
        if (name.Contains('<') || !Included(TypeAccess(type.Attributes), visibility)) return false;
        var parent = type.GetDeclaringType();
        return parent.IsNil || Visible(reader, parent, visibility);
    }
}
