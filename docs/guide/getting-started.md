# Getting started

LizardDocs uses the .NET SDK to build and package your documentation. The generated site is ordinary HTML, CSS and JavaScript.

## Build from source

```sh
dotnet build src/LizardDocs.Tool
dotnet run --project src/LizardDocs.Tool -- new ../atlas-docs --name "Atlas Docs"
dotnet run --project src/LizardDocs.Tool -- package --root ../atlas-docs
```

The package is created at atlas-docs/artifacts/lizarddocs-site.zip. Extract it into your web directory, keeping its folders intact.

## Install the local .NET tool package

From the LizardDocs repository:

```sh
dotnet pack src/LizardDocs.Tool -c Release -o artifacts/packages
dotnet tool install LizardLabs.LizardDocs --version 0.2.0 --tool-path artifacts/tools --add-source artifacts/packages
```

The tool executable is artifacts/tools/lizarddocs (lizarddocs.exe on Windows). Add that directory to PATH or invoke it directly. A public NuGet publication is not required for a local installation.

```sh
lizarddocs new atlas-docs --name "Atlas Docs"
lizarddocs package --root atlas-docs
```

## Update the pages

Edit Markdown under the configured source directory. Add each published page to nav in lizarddocs.yml, then rebuild. Only navigation pages and their public assets are published; unlisted Markdown drafts are not silently included.

Use local assets and relative Markdown links. A link to ../configuration.md becomes a link to the corresponding HTML page. Keep assets/ beside the Markdown for images and custom CSS.

## Recommended standalone project layout

Keep the documentation project separate from the LizardDocs generator. A
standalone project can sit in its own repository or in its own directory in
the product repository. Use one source of truth for the Markdown.

```text
product-docs/
  lizarddocs.yml           Site configuration and published navigation
  docs/                    Markdown and public assets
    index.md
    guide/
    assets/
      images/
      theme/
        site.css          Optional project styles
  .config/
    dotnet-tools.json     Optional pinned tool manifest, if using a package feed
  lizarddocs.deploy.yml   Optional private FTP/FTPS settings; ignore in Git
  .lizarddocs-deploy/     Private per-destination publish state; ignore in Git
  site/                   Generated output; ignore in Git
  artifacts/              Generated ZIPs; ignore in Git
```

- Keep branding, navigation, repository and footer links, and SEO settings in
  `lizarddocs.yml`. Reference optional project CSS with `extra_css`, relative to
  `docs/` (for example, `assets/theme/site.css`). A generator fork is not needed
  for these customizations. See [configuration](../configuration.md) for the
  supported settings.
- Keep the executable out of the repository. Use a locally built tool package,
  or pin a version in a local .NET tool manifest when you have a package feed.
- Use `docs/assets/` for files you intend to ship; files placed there are copied
  as-is. Do not put drafts, deploy settings, or other private files there. A
  separate root-level `static/` directory is a possible future convention, not
  a directory the generator currently copies automatically.
- The configured pages determine what to build. The FTP/FTPS manifest records
  which page URLs LizardDocs actually published to that destination; builds and
  ZIPs do not update it. Use a [deployment dry run](../deployment.md) to review
  planned uploads and missing-page actions before choosing Keep, Archive stub,
  or Delete. The manifest is not a full publication history.

If authoring and publishing live in separate repositories, edit the Markdown in
the authoring repository. Sync only approved pages and assets one way, record
the source commit, and keep the public page paths stable.

[Configure another project](../configuration.md).
