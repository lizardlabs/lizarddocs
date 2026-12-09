# Configuration

Each project has its own lizarddocs.yml. The older documentation.yml filename is also accepted for migration. Neither filename implies DirectSharp-specific rules.

## Names and appearance

```yaml
site_name: Atlas Docs
site_description: Guides for the Atlas API.
site_url: https://example.org/atlas/
docs_dir: docs
site_dir: site
brand_mark: A
brand_label: Documentation
logo: assets/atlas.svg
favicon: favicon.svg
theme_color: '#3757b5'
theme_switcher: true
tagline: Clear guides for the Atlas platform.
sidebar_note: API guides and integration examples.
language: en
```

Only site_name and nav are required. docs_dir defaults to docs and site_dir to site. The source must stay inside the project root. Output must remain separate from source and cannot replace an unrecognized existing directory. theme_color uses six hexadecimal digits. A local logo is optional; HTTP(S) logo URLs are also accepted.

`favicon` is an optional path relative to the Markdown source directory; SVG works without an image build step. The small header theme button cycles system, light and dark, remembering the choice locally. System is the default; without JavaScript the CSS still follows the operating system. Set `theme_switcher: false` to hide the control. Code colours use distinct Visual Studio-style blue keywords, red strings and green comments in light mode, with corresponding brighter dark-mode colours.

## Static HTML templates

Choose a template in the project YAML:

```yaml
template: hallmark
```

- `classic` (default): the original documentation layout and styling.
- `hallmark`: an editorial, Specimen-inspired reference manual with ruled index rows, serif headings, warm paper and a matching dark mode. All fonts are local system fonts.

- `cobalt`: cool paper, blue technical chrome, graphite code and keycap controls for API and SDK documentation.
- `terminal`: green monochrome, monospaced type and restrained rules for CLI and infrastructure documentation; dark mode is its signature look.
- `almanac`: slate stock, a pale reading sheet, sans-serif headings and serif prose for specifications and manuals.

- `console`: graphite and amber, instrument-style controls and calm typography for operations and developer tools.
- `blueprint`: whiteprint/cyanotype-inspired technical drawings, blue monochrome and square keylines for engineering references.
- `grid`: Swiss-inspired bold typography, ultramarine fields and red selection markers for modular documentation.

- `vantage`: blue-black steel, lime accents, fine frames and lightweight headings.
- `lumen`: violet-black and brass at night, indigo on bone by day, with serif display typography.
- `dusk`: muted slate and periwinkle, calm typography and softly rounded reading surfaces.
- `studio`: cool proof paper, cadmium-orange details and editorial headings.
- `brutal`: high-contrast ink, heavy rules and a yellow accent, with bold headings.

- `ink`: white stock, black typography, restrained teal and rounded controls.
- `midnight`: midnight-blue and azure with lightweight display typography and square surfaces.
- `coral`: warm grey and muted coral, with straightforward product-documentation typography.

- `sage`: light sage-green stock, forest accents and soft guide panels.
- `harbor`: pale harbor blue, darker nautical ink and technical cards.
- `slate`: cool gray stock, graphite accents and compact enterprise styling.
- `walnut`: warm brown stock, wood-toned ink, serif display type and ruled indexes.
- `orchid`: lavender stock, violet accents and softly rounded technical cards.

All twenty-one templates use the same Markdown renderer, navigation, anchors, offline search, syntax highlighting, theme switcher and integrations. The `theme_color` and `extra_css` settings remain available. Unknown template names are rejected. Rebuild to switch styles; no Markdown migration is needed. To compare without replacing existing output, run `lizarddocs build --root . --output site-preview` after selecting the template. All skins support system, light and dark modes and use only local assets. The Hallmark-inspired skins share the same HTML layout and differ by CSS. The configured `theme_color`, when supplied, overrides the light-mode accent. Omit this key to use each skin’s own default accent.

## Navigation and home cards

```yaml
nav:
  - Start:
      - Overview: index.md
      - Quick start: guide/quick-start.md
  - Reference:
      - API: api.md
home_cards:
  - title: Quick start
    description: Follow one complete request.
    page: guide/quick-start.md
```

Every published page needs one navigation entry. The homepage is index.md. Home cards are optional and must link to published pages. Topic folders are preserved: guide/quick-start.md becomes guide/quick-start.html. A section landing page guide/index.md becomes guide.html; only the root homepage uses index.html.

## Repository and footer

```yaml
repo_url: https://github.com/example/atlas
repository_label: Source
edit_uri: edit/main/docs/
show_source_link: false
external_links_new_tab: true
footer_links:
  - Company: https://example.org/
  - Privacy: https://example.org/privacy/
extra_css:
  - assets/custom.css
extra_javascript:
  - assets/custom.js
```

The embedded theme always supplies its own search and presentation assets. Extra assets are local and copied with the site. Footer and repository URLs must be HTTP(S) URLs without credentials. Omit `footer_links` to omit that footer. LizardDocs supplies no legal policies: link to your own.

`show_source_link` defaults to true, but a source link appears only when both `repo_url` and `edit_uri` are set. Set it to false to remove “View Markdown” while keeping the header repository link. `external_links_new_tab` defaults to false. When true, HTTP(S) links to other origins open with `target="_blank"` and `rel="noopener noreferrer"`; relative links, fragments, email links and absolute links to `site_url`'s origin retain their normal navigation. Existing `rel` tokens are preserved. The option applies to content, header and footer links, including the 404 page.

## Cookie consent and optional analytics

```yaml
google_analytics_id: ''
cookie_consent:
  enabled: true
  privacy_url: https://example.org/privacy/
  popup_color: '#d86016'
  button_color: '#102144'
```

Both integrations are off by default. Enabling cookie consent adds Cookie Consent 3.0.3 CSS and JavaScript from cdnjs to each page's head, with the classic bottom-left notice and a control to revisit the choice. Its legal-policy link uses `privacy_url`. These are optional external assets; reading pages, navigation and search still work without them.

Leave `google_analytics_id` empty to make no Google Analytics requests. To enable GA4, set a `G-…` measurement ID and enable cookie consent. The notice then offers allow/decline choices. The analytics script loads only after an explicit or previously saved allowance; a blocked consent library leaves analytics unloaded. Revoking the choice disables collection and updates consent. Advertising storage and personalisation remain denied. This integration records a visitor's choice. Without analytics, the banner is informational; with GA4, analytics is opt-in. The pinned CDN files use SHA-256 Subresource Integrity calculated from the cdnjs upstream repository, anonymous CORS and no-referrer. The CDN receives a request when the banner is enabled even before analytics consent. You can omit `privacy_url` when a local cookies policy is configured. The link then resolves correctly on nested pages and offline HTML. Revocation disables subsequent analytics collection but is not a guarantee of deletion of all previously stored or transmitted data.

## Adopt trusted earlier generated output

```yaml
legacy_marker: .previous-generator.json
legacy_generator: PreviousGenerator
```

Use these only when intentionally migrating an output directory or ZIP that carries that exact ownership marker. They do not authorize replacing arbitrary directories. New builds always write the LizardDocs marker.


## Optional public website metadata and policy pages

```yaml
site_url: https://docs.example.com/
seo:
  indexable: true
  structured_data: true
  author: Example Publisher
  publisher: Example Publisher
  locale: en_US
  social_image: https://docs.example.com/assets/social-cover.png
  social_image_alt: Product documentation
  twitter_site: '@example'
  google_verification: ''
  bing_verification: ''
  pages:
    index.md:
      title: Product documentation — guides and API reference
      description: Learn to install, configure and use the product.
    legal/privacy.md:
      noindex: true
legal_pages:
  cookies: legal/cookies.md
  disclaimer: legal/disclaimer.md
  terms: legal/terms.md
  privacy: legal/privacy.md
cookie_consent:
  enabled: true
  popup_color: '#102144'
  button_color: '#d86016'
google_analytics_id: ''
```

Basic title, description and social metadata are always generated. The optional SEO mapping adds publication metadata, verification tags, social sharing images, and Schema.org WebSite/WebPage JSON-LD. Social images must already exist at their absolute HTTPS URL; the generator does not download them. Search engines decide what to display; keywords are deliberately not generated. Page overrides are keyed by published Markdown paths. A noindex page is removed from the sitemap; site-wide indexable: false also removes the sitemap and allows crawlers to read the noindex directives. This is not access control.

Each legal page is a normal, author-maintained Markdown file in the documentation directory. List it once in legal_pages rather than nav: the generator publishes it, validates links, includes it in search, and adds a relative footer link on every page. The four entries are independent and optional. A local cookies page supplies the consent link when privacy_url is omitted. Existing absolute footer_links and external privacy_url are still supported.

See the [public-site example](https://github.com/lizardlabs/lizarddocs/tree/feature/hallmark-template/examples/public-site) for complete draft content. Review the actual controller identity, contact information, hosting, log retention, analytics, vendors, international transfers, applicable law and product-specific license/purchase arrangements before enabling the pages on a production site. Draft examples are not a compliance guarantee and should never be published unchanged.

## Generated .NET API navigation

```yaml
nav:
  - Home: index.md
  - API reference: api.md
api_navigation:
  - api.pages.json
```

Run `lizarddocs dotnet-api MyLibrary.dll MyLibrary.xml docs/api.md --split` before building. The generated manifest explicitly lists the type pages to publish, keeping unpublished or obsolete Markdown out of the site. Each page links to known same-assembly types and methods. The generated relationships have offline SVG diagrams, textual lists and Mermaid source. See [commands](commands.md) for the generation workflow.

Generated type pages group public members into constructors, methods, properties/indexers, events and fields/constants. XML `P:`, `E:` and `F:` references resolve to the same stable member anchors as method references. Property/event accessor methods are not duplicated in the method list.

API visibility is selected when generating the Markdown reference (`--visibility public|protected|all`); it defaults to `public`. Keep EntityWright and other public library sites on `public`. See [commands](commands.md).

## Social sharing (optional)

```yaml
site_url: https://docs.example.org/
social_share:
  enabled: true
  networks: [x, linkedin, facebook, reddit, bluesky]
  hashtags: [DirectSharp, dotnet]
```

Disabled by default. When enabled and the effective `site_url` is set, each published page (except the generated 404 page) gets a restrained text-link sharing row below its article. The canonical URL and page title (including SEO title overrides) are encoded at build time, so local preview addresses and tracking parameters are never shared. The supported networks are `x`, `linkedin`, `facebook`, `reddit`, `bluesky`, and `hackernews`; the first five are the default. Choose any subset in your preferred order. Omit `hashtags` for none; an optional leading `#` is accepted in quoted values. X and Bluesky prefill hashtags; Reddit and Hacker News prefill the title, and LinkedIn/Facebook receive the URL and use its existing social metadata. Users review and submit their own posts. No external SDKs, images, scripts, analytics, cookies, or share counters are added. Links open in a separate tab with `noopener noreferrer`; the selected service receives the URL only when the visitor follows the link (subject to browser/network behavior). Missing `site_url` hides the row rather than sharing local file or preview URLs. `--site-url` can provide the canonical base at build time. Sharing is independent of `seo.indexable`; opt in only for content approved for public distribution. Link-based share endpoints are controlled by each network and may change.
