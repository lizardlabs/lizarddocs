# Commands

The commands below use an installed lizarddocs tool. During source development, use dotnet run --project src/LizardDocs.Tool -- followed by the same command.

| Command | Result |
| --- | --- |
| new PATH --name NAME | Create a small site in a new or empty directory |
| check | Validate configured pages, local links, anchors and assets |
| build | Write the complete static site |
| package | Build, validate and create an uploadable ZIP |
| site-check | Validate existing generated output |
| serve | Serve existing generated output on loopback HTTP |
| deploy | Build, validate and upload the site using private FTP/FTPS settings |

## Common options

Use --root PATH to choose the project. Without it, the tool searches upward from the current directory for lizarddocs.yml or documentation.yml.

Use --output PATH with build, package, site-check, serve or deploy. Relative output, archive and explicit deployment-configuration paths are resolved from the caller's working directory. Use --archive PATH with package to choose a separate ZIP path. The default archive is PROJECT/artifacts/lizarddocs-site.zip.

Use --site-url https://example.org/docs/ with build, package or deploy to override the canonical publication URL. An empty value suppresses canonical URLs, sitemap and robots output. Use --port NUMBER with serve; 8080 is the default and 0 selects an available local port.

`deploy --dry-run` builds and validates the site, then lists public upload paths without connecting or reading credential values. `--deploy-config PATH` chooses a private settings file instead of PROJECT/lizarddocs.deploy.yml. Both options require deploy. See [deployment](deployment.md) for configuration, credential handling and update limitations. Ctrl+C cancels deployment with exit code 130; ordinary failures return 1.

```sh
lizarddocs package --root atlas-docs --site-url https://example.org/atlas/
lizarddocs serve --root atlas-docs --port 8080
```

## Failure and output safety

Success returns exit code 0; invalid input, validation failure or an I/O failure returns 1. Failed checks do not report a successful build. Failed source/output validation preserves previous generated output and ZIP files. Builds use staging directories and ZIP entries have deterministic timestamps.

## .NET API reference (first version)

Enable `GenerateDocumentationFile` in the target C# project and build it. Then run:

```sh
lizarddocs dotnet-api bin/Release/net10.0/MyLibrary.dll bin/Release/net10.0/MyLibrary.xml docs/api-reference.md
```

Add `API reference: api-reference.md` to the site navigation and build normally. The tool reads PE metadata without loading or executing the library or its dependencies. Public declared constructors, methods, properties, indexers, events and fields are matched to XML comments by documentation ID; missing summaries are explicit. Overloads have stable anchors, and local `cref` links resolve within the generated reference. Generated files may be refreshed but existing hand-written files are protected. Signatures are derived from CLR metadata with C# primitive aliases and generic parameter names; complete inherited-member reconstruction, nullable annotations, exact default values, generic constraints and cross-assembly links are not included in this first version. XML DTDs are prohibited and comments are encoded before rendering.

### Per-type pages and relationships

Add `--split` to the `dotnet-api` command to generate an index, a sibling `-types` directory and a `.pages.json` navigation manifest. Keep the index in `nav` and list the manifest under `api_navigation` (paths relative to the documentation directory). Each public type, including interfaces without declared methods, gets its own page. The generator lists base types, interface metadata entries, direct derived types, derived interfaces, implementing types and indirect descendants reachable in the inspected assembly. It renders an offline SVG preview and includes editable Mermaid class diagram source. No Mermaid JavaScript or CDN is required. Relationships across other assemblies are shown as external type names, not expanded. Interface entries reflect compiled metadata, not necessarily only interfaces explicitly named in C# source. Old generated pages are not automatically deleted, but obsolete pages are removed from the current manifest and index. Do not commit generated files; generate before check/build/package.

Public property accessors are shown with their actual accessibility, including private setters and init-only setters. Indexed properties use their CLR property names and parameter signatures. Events show the delegate type, and fields show static, readonly or const modifiers; constant values, nullable annotations, exact defaults and full C# declaration reconstruction are not implemented. Enum members are included as public literal fields. XML `value` is rendered alongside other documentation tags. Coverage counts now include all supported public member kinds.

### API visibility

The default is `--visibility public`: externally visible public types and their public members only. `--visibility protected` additionally includes protected and protected-internal extension points on accessible types. `--visibility all` includes internal and private declarations for internal documentation. Compiler-generated names and special accessor methods remain excluded. A public property still shows its non-public setter accessibility, without treating the setter as a separate member. Use separate output directories for public and internal documentation; visibility is a selection filter, not a confidentiality or sanitization guarantee. Regenerate before packaging and do not publish internal output accidentally. The split manifest includes only selected type pages; previously generated, now-unlisted source pages are not deleted automatically.

### Inherited documentation and ancestor API

Top-level XML `inheritdoc` with an explicit `cref` is resolved when its target is a documented type or member selected in the same assembly. Chained references are followed with cycle protection; local sections override matching inherited sections (for example, `summary` or a named `param`). An implicit type-level `inheritdoc` uses a documented base type, or an unambiguous documented base interface. Implicit method-level resolution is limited to ordinary CLR overrides on non-generic class hierarchies with matching XML signatures. Unsupported or ambiguous cases remain marked unresolved; nested `inheritdoc`, XPath `path`, parameter renaming, generic substitution and automatic interface implementation matching are not resolved. Coverage includes resolved summaries. Type pages also link to members declared on visible ancestor types, grouped by declaring type. This is a reference to the declarations, not a reconstructed list of the exact inherited callable surface; constructors are excluded, and members hidden by name or affected by generic substitutions may differ. Only selected visibility is included.
