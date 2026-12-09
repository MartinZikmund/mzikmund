# mzikmund.dev design system

> **Redesign in progress.** Tokens, type ramp, breakpoints and component visuals
> are now specified in [`design/fluent-redesign.md`](design/fluent-redesign.md),
> which wins where the two disagree. This file stays the reference for markup,
> icons, the asset pipeline and the JavaScript hook contract.

Fluent Design translated to the web. Bootstrap was removed; this is the complete
replacement vocabulary.

## Cascade

Declared once at the top of `Styles/_tokens.scss`:

```css
@layer tokens, base, layout, components, utilities;
```

A component rule can never be beaten by a base rule regardless of selector
specificity, and utilities always win. Never write `!important`.

## Files

| File | Contains |
|---|---|
| `Styles/_tokens.scss` | All custom properties, light/dark/high-contrast |
| `Styles/_fonts.scss` | Self-hosted `@font-face` (Inter, JetBrains Mono) |
| `Styles/_base.scss` | Reset, element defaults, focus, skip link |
| `Styles/_layout.scss` | `.container`, `.section`, `.card-grid`, `.article-layout` |
| `Styles/_code.scss` | ColorCode token colours + GitHub Gist dark theme |
| `Styles/components/*.scss` | nav, controls, card, hero, article, toc, footer, comments |
| `Styles/_motion.scss` | Page transitions, connected animation, Reveal, entrances |
| `Styles/_utilities.scss` | The ~25 utilities actually used |

## Tokens

Never hard-code a colour, size, radius or duration. Everything is a
`--mz-*` custom property.

- **Type**: `--mz-text-caption|body|body-large|subtitle|title|title-large|display`
- **Fonts**: `--mz-font-sans` (UI), `--mz-font-reading` (article body), `--mz-font-mono` (code)
- **Weight**: `--mz-weight-regular|medium|semibold` — Fluent uses SemiBold, never Bold
- **Space**: `--mz-space-1..10` on a strict 4px grid (4, 8, 12, 16, 24, 32, 36, 48, 64, 96)
- **Radius**: `--mz-radius-control` (4px), `--mz-radius-card` / `--mz-radius-overlay` (8px), `--mz-radius-pill`
- **Elevation**: named after the Fluent levels — see below
- **Surfaces**: `--mz-bg-base|secondary|tertiary|elevated`, `--mz-card`, `--mz-layer`, `--mz-acrylic`
- **Text**: `--mz-text-primary|secondary|tertiary|disabled|on-accent`
- **Strokes**: `--mz-stroke-card|control|control-strong|divider|focus`
- **Accent**: `--mz-accent-light-3..dark-3`, applied via `--mz-accent-text|fill|fill-hover|subtle`
- **Smoke**: `--mz-smoke` — the scrim behind a modal `<dialog>::backdrop` only; menus and flyouts get a transparent backdrop

Colour values are the real WinUI 3 theme resources, not approximations.

### Theming

`<html>` carries `data-theme="light|dark"`, written by `ThemeSwitchManager`
render-blocking in `<head>`. The server renders **no** theme attribute, so
without JS the `prefers-color-scheme` fallback in `_tokens.scss` applies.

## Components

### Header
```html
<header class="site-header">
  <div class="container site-header__inner">
    <button class="site-header__toggle" data-nav-toggle aria-expanded="false" aria-controls="site-drawer">
    <a class="site-brand"><img><span class="site-brand__name">
    <nav class="site-header__nav">            <!-- md and up -->
      <ul class="site-nav" id="site-nav">
        <li><a class="site-nav__link" aria-current="page">
    <div class="site-header__actions">
      <a class="site-header__action">         <!-- icon button -->
      <div class="theme-menu" id="theme-dropdown">…
</header>

<dialog class="site-drawer" id="site-drawer">  <!-- below md -->
  <div class="site-drawer__pane">
    <div class="site-drawer__header"><button class="site-drawer__close" data-nav-close>
    <ul class="site-drawer__list">
      <li><a class="site-drawer__link" aria-current="page"><svg class="icon">Label
    <ul class="site-drawer__list site-drawer__list--secondary">
```

The nav items are declared once in `_Layout.cshtml` (`navItems`) and rendered
into both the top row and the drawer. `aria-current="page"` draws the accent
pill in both.

The drawer is a modal `<dialog>` opened with `showModal()`: focus trap, Escape,
inert background and top layer come from the platform. `.site-drawer__pane`
must keep filling the dialog with no dialog padding, because `SiteNav` treats a
click whose target is the `<dialog>` itself as a click on the scrim.

### Footer
`.site-footer` > `.site-footer__main` (`.site-footer__about`, `.site-footer__nav`,
`.site-footer__social`) + `.site-footer__meta`.

### Buttons
`.btn` plus exactly one variant: `.btn--accent` (primary, one per view region),
`.btn--standard` (secondary), `.btn--subtle` (tertiary), `.btn--accent-subtle`
(hyperlink button). Sizes: `.btn--sm`, `.btn--lg`. `.btn--icon` makes it square
(needs an `aria-label`), `.btn--block` full width. Works on `<a>`, `<button>`
and `<span>`. Disabled: `:disabled`, `[aria-disabled="true"]` or `.is-disabled`.

Arrow nudge: `<span class="btn__arrow">→</span>`.

### Form fields
```html
<div class="field">
  <label class="field__label" for="x">Name</label>
  <input class="input" id="x" aria-describedby="x-hint">   <!-- also textarea, select -->
  <p class="field__hint" id="x-hint">…</p>               <!-- or .field__error -->
</div>
```

`[aria-invalid="true"]` on the input gives the critical underline. Wrap a
`<select class="input">` in `<span class="select">` for the Fluent chevron.
`.input-group` puts a leading `.icon` inside an input. `.check` is a label
wrapping a native checkbox or radio; `.toggle` + `.toggle__track` is a
ToggleSwitch built on `<input type="checkbox" role="switch">`.

### InfoBar
`.infobar` + `.infobar--success|caution|critical` (none = informational), with
`.infobar__icon`, `.infobar__body`, `.infobar__title`, `.infobar__actions`.

### Cards
```html
<article class="card">
  <div class="card__media">                     <!-- or card__media card__media--empty -->
    <img class="card__image" loading="lazy">     <!-- --empty: img.card__placeholder -->
    <span class="card__play">…</span>            <!-- videos only -->
  </div>
  <div class="card__body">
    <ul class="card__categories"><li><a class="badge badge--subtle">…</a></li></ul>
    <h3 class="card__title">
      <a class="card__link" href="…">Title</a>   <!-- stretched link covers the card -->
    </h3>
    <div class="card__excerpt">                  <!-- + card__excerpt--short for 2 lines -->
    <div class="card__footer meta"><span class="meta__item">…</span></div>
  </div>
</article>
```

`.card__link::after` covers the whole card and its text is the accessible
name. Anything else that must stay clickable (the category chips, links in an
excerpt) needs `position: relative; z-index: 1` — both are already handled in
`_card.scss`; don't add other interactive elements without doing the same.

The card is a size container (`container: card / inline-size`): from 30rem of
its own width the media moves beside the text. That only happens in a
single-column grid, so no viewport breakpoint is involved.

Grid wrapper: `.card-grid` (auto-fitting, no column classes).

**Post cards** add `.card--row` and are list rows rather than tiles: the
thumbnail sits beside the text and the categories move into the footer as one
chip plus a `+N` count.

```html
<article class="card card--row">               <!-- + card--lead for the newest post on the home page -->
  <div class="card__media">…</div>
  <div class="card__body">
    <h3 class="card__title"><a class="card__link" href="…">Title</a></h3>
    <div class="card__excerpt">…</div>
    <div class="card__footer">
      <div class="meta"><span class="meta__item">…</span></div>
      <ul class="card__categories">
        <li><a class="badge badge--subtle">First category</a></li>
        <li class="badge card__more">+2</li>
      </ul>
    </div>
  </div>
</article>
```

Still driven by the card's own width: below 30rem the image sits on top at 2:1
(no placeholder when the post has no image), from 30rem it fills the left 44%
of the card edge to edge, as tall as the text, and from 48rem `.card--lead`
shows a 16:9 image over 58% with a Title-sized heading. Wrap them in
`.card-grid.card-grid--list` — two columns once each row can be 30rem wide, and
a lead card spans the full row.

### Link list
Navigation targets are rows on one shared layer, not a card each:
`ul.link-list` (+ `--columns`) > `li` > `a.link-row` with `.link-row__icon`,
`.link-row__text` (`.link-row__title`, `.link-row__description`), an optional
`.badge.badge--count` or `.link-row__meta`, and `.link-row__chevron`. Used by
the category index and the contact page.

### Badges and tags
`.badge` (neutral) + `.badge--subtle|accent|count`. Tag chips: `.tag`
(+ `.tag__count`, `.tag--empty`) inside a `.tag-list`. The tag index wraps its
list in `.tag-index` with a filter box (see `ListFilter.ts` below).

### Pagination
Hand-written in `_PostList.cshtml` (no `PagedListPager`):
`nav.pagination` > `a.pagination__link.pagination__link--prev`,
`ol.pagination__pages` (links, `aria-current="page"`, `li.pagination__ellipsis`),
`p.pagination__status` and `a.pagination__link--next`. Below `sm` the page
numbers give way to the "Page 3 of 12" status.

### Article
`.prose` on the content wrapper. Styles every element the Markdig pipeline can
emit — do not add per-element classes in templates.

A post page is one `.article-layout` holding, in source order,
`header.post-hero.article-layout__header` (`_PostHero.cshtml`: category chips,
`h1.post-hero__title`, `.post-hero__meta`, then `.post-hero__banner`),
`aside#toc-container.toc.article-layout__aside` and `.article-layout__main`
(`article.blog-post` > `.post-content.prose` + `footer.post-footer`, then
`.comments`). Below `xl` the TOC is a flyout from a floating button beside back-to-top; from `xl` it is a sticky rail and the
reading column stays centred on the page, with a matching margin on the left. `PostPreview` and `PostEmbed` use the
same layout without the aside, which collapses it to one centred column.

Inside `.prose` the text keeps to `--mz-measure`, while code blocks, gists,
figures and tables of five or more columns take `--prose-breakout`, which
equals the measure: they line up with the text edges and never protrude.
From `xl` the article measure grows from 42rem to 46rem (set on
`.article-layout`), since code is the thing that needs the room. Markdig custom containers (`::: note`,
`tip`, `warning`, `danger` and their synonyms) render as InfoBars.

Code: `CodeBlocks.ts` wraps each ColorCode block (`div.csharp > pre`) or plain
fence (`pre > code`) in `.code-block` with a `.code-block__header` (language
name + `.btn.code-block__copy`). Before it runs, and without JavaScript, the
ColorCode wrapper shows a header of the same height through `::before`, so the
upgrade shifts nothing. Syntax colours are the `--mz-code-*` tokens in
`_code.scss`; gist embeds are re-themed with the same tokens from an unlayered
block there (GitHub's stylesheet is unlayered and would otherwise win).

### Other
`.empty-state` (+ `.empty-state__title`), `.page-note`, `.contact` /
`.contact-card`, `.error-page`, `.prose-page` (+ `.prose-page__meta` for the
effective-date line of a policy), `.author-bio`, `.toc`, `.reading-progress`,
`.back-to-top`.

`ListFilter.ts` filters a long server-rendered list in place: `[data-filter]`
root, `[data-filter-controls][hidden]` (revealed by the script),
`[data-filter-input]`, `[data-filter-item="text"]` per entry and a
`[data-filter-status]` live region.

`.comments`, `.comment` (+ `--reply`, `--tombstone`, `__badge`, `__actions`, `__action`, `__editor`),
`.comment-composer`, `.signin-dialog` — the comments section and the site's first
modal. Comments are plain rows separated by dividers, not cards; their buttons,
inputs and badges are the shared `.btn`, `.input`/`.field` and `.badge` (the
`comment__*` classes on them only position). `_Comments.cshtml` and
`CommentRenderer.ts` emit the same markup and must change together. Every `[hidden]` inside `.comments` is forced to
`display: none`, because the component rules set `display` on the same elements.

## Motion

Uses the **published Fluent values**, not approximations
([timing and easing](https://learn.microsoft.com/windows/apps/design/motion/timing-and-easing)):

| Token | Value | Use for |
|---|---|---|
| `--mz-ease-entrance` | `cubic-bezier(0, 0, 0, 1)` | Anything arriving — "fast out, slow in" |
| `--mz-ease-exit` | `cubic-bezier(1, 0, 1, 1)` | Anything leaving |
| `--mz-ease-standard` | `cubic-bezier(0.55, 0.55, 0, 1)` | Point-to-point on existing elements |
| `--mz-duration-faster` | 83ms | Opacity-only changes |
| `--mz-duration-fast` | 167ms | `ControlFastAnimationDuration`; exits |
| `--mz-duration-normal` | 250ms | `ControlNormalAnimationDuration` |
| `--mz-duration-slow` | 333ms | Larger travel, page transitions |

Four mechanisms, each a progressive enhancement that degrades to nothing:

- **Page transitions** — cross-document View Transitions (`@view-transition { navigation: auto }`).
  The header and footer hold still via `view-transition-name`, so only content moves.
- **Connected animation** — Fluent's card→detail morph. `Motion.ts` assigns
  `view-transition-name: post-hero-image` to the clicked card's image; the post
  banner carries the same name, so the image travels between pages.
- **Entrances** — scroll-driven via `animation-timeline: view()`. No JS, no
  IntersectionObserver, and they replay as you browse. Section heads only: cards
  no longer animate in, their hover is a shadow step plus Reveal.
- **Reveal** — the pointer-tracked radial highlight. `Motion.ts` publishes
  `--mz-reveal-x/y` from one delegated, rAF-coalesced listener.

## Elevation

Windows 11 publishes discrete
[elevation values](https://learn.microsoft.com/windows/apps/design/signature-experiences/layering),
so the tokens are named after what a surface **is**, not how deep its shadow is:

| Token | Fluent level | Used by |
|---|---|---|
| `--mz-elev-layer` | Layer (1) | TOC panel, author bio, code blocks — content layers |
| `--mz-elev-control` | Control (2) | Controls at rest |
| `--mz-elev-card` | Card (8) | Cards, taxonomy cards, back-to-top |
| `--mz-elev-tooltip` | Tooltip (16) | Card and back-to-top hover |
| `--mz-elev-flyout` | Flyout (32) | Theme flyout, navigation pane |
| `--mz-elev-dialog` | Dialog (128) | Sign-in and report dialogs |

Two rules that come from the guidance rather than taste:

1. **Shadow and contour work together.** Every level pairs its shadow with a 1px
   stroke, so surfaces using these also carry a `--mz-stroke-*` border.
2. **Dark theme deepens the same levels.** "The intensity of the rendered shadow
   changes depending on the theme at parity of value" — the level does not
   change between themes, only its intensity.

## Materials

Per the [materials guidance](https://learn.microsoft.com/windows/apps/design/signature-experiences/materials):
**Mica is opaque and for long-lived surfaces; Acrylic is translucent and for
transient, light-dismiss ones.**

| Surface | Material | Why |
|---|---|---|
| Site header | Acrylic-style translucency | Long-lived, but the web idiom of content scrolling under glass is worth keeping |
| Theme flyout | True Acrylic | Transient and light-dismiss — textbook Acrylic |
| Navigation pane | True Acrylic over Smoke | Transient; modal, so it gets the scrim |

Both transient surfaces are in the **top layer** (the flyout as a popover, the
pane as a modal dialog), which matters for more than z-order: a
`backdrop-filter` nested inside an ancestor that itself has a `backdrop-filter`
samples that ancestor's output rather than the page behind it, so acrylic on a
surface inside the header never actually frosts. The top layer escapes that, and
also supplies light-dismiss and Escape — the scripts only handle positioning,
focus and arrow keys.

### Two popover gotchas

Both apply to the theme flyout (`.theme-menu__list`):

1. The UA hides a closed popover with `[popover]:not(:popover-open) { display:
   none }` — a **user-agent** rule, which any author `display` on the element
   beats. Never set `display` on a popover outside `:popover-open`.
2. The UA also gives every popover `border: solid`, `inset: 0` and
   `margin: auto`. All need resetting, or a black border frames the menu and
   the auto margin fights explicit positioning.

The drawer's slide uses `transition-behavior: allow-discrete` on `display` and
`overlay` plus `@starting-style`; without support it simply appears.

### Two traps

`@view-transition` **must not sit inside `@layer`** — Chrome silently ignores it
there, disabling page transitions entirely. It is deliberately un-layered in
`_motion.scss`.

Raising card content above the Reveal highlight uses `z-index` **without**
`position: relative`. Cards are flex containers, so `z-index` applies to their
static flex items; adding `position` would make `.card__body` the containing
block for `.card__link::after` and shrink the stretched link, making the card
image un-clickable.

## Icons

Inline SVG sprite in `Pages/Shared/_IconSprite.cshtml`, generated from the
`bootstrap-icons` package. Never use `<i class="bi bi-*">`.

```html
<svg class="icon" aria-hidden="true"><use href="#i-github"></use></svg>
```

Sizes: `.icon` (1em), `.icon--lg` (1.25em). Available ids: `i-github`,
`i-twitter-x`, `i-youtube`, `i-facebook`, `i-code-slash`, `i-calendar3`,
`i-arrow-left`, `i-arrow-up`, `i-inbox`, `i-circle-half`, `i-sun`,
`i-moon-stars`, `i-play-circle`, `i-play-fill`, `i-file-earmark-pdf`, `i-list`, `i-list-ul`,
`i-link-45deg`, `i-check-lg`, `i-image`, `i-rss`, `i-tag`, `i-folder2-open`,
`i-chevron-right`, `i-chat-left-text`, `i-hand-thumbs-up`,
`i-hand-thumbs-up-fill`, `i-reply`, `i-flag`, `i-trash3`, `i-person-circle`,
`i-google`, `i-apple`, `i-envelope`, `i-x-lg`, `i-pencil`, `i-clock`,
`i-house`, `i-journal-text`, `i-camera-video`, `i-box-arrow-up-right`.

To add one: edit the `ICONS` array in `Scripts/build-assets.mjs`, run
`npm run build:assets`, and **commit the regenerated sprite**.

`build:assets` is deliberately not part of `npm run build`. MSBuild globs
Content and Razor items at *evaluation* time, before any target runs, so an
asset regenerated during the build lands one build late — which silently ships
a stale sprite and a missing icon. Both its outputs (`wwwroot/fonts` and
`_IconSprite.cshtml`) are committed, so builds always compile what you can see
in the diff.

## Utilities

`.mt-0..8`, `.mb-0..8`, `.text-center`, `.text-secondary`, `.text-tertiary`,
`.text-accent`, `.text-caption`, `.text-body-large`, `.lead`, `.fw-semibold`,
`.no-underline`, `.break-word`, `.flex`, `.items-center`, `.justify-center`,
`.justify-between`, `.flex-wrap`, `.gap-2|3|4`, `.full-bleed`, `.hide-sm`,
`.show-sm-only`.

Prefer letting a component own its spacing over reaching for a utility.

## Asset pipeline

`npm run build` (run automatically by `dotnet build` via the `NpmBuild` MSBuild
target) compiles SCSS to `site.css` and `site.min.css`, type-checks with
`tsc --noEmit`, bundles TypeScript with esbuild, and verifies the bundles.
Fonts and the icon sprite are generated separately by `npm run build:assets`
and committed (see the Icons section).

TypeScript is bundled by esbuild into three fixed, unhashed entry points:

| Output | Format | Loaded as | Where |
|---|---|---|---|
| `wwwroot/js/theme-init.js` | IIFE | blocking classic `<script>` | every page, in `<head>` |
| `wwwroot/js/site.js` | ESM | `<script type="module">` | every page, in `<head>` |
| `wwwroot/js/comments.js` | ESM | `<script type="module">` | post pages only |

Three rules hold this together:

- `theme-init.js` must never become a module. Module scripts are ALWAYS
  deferred, and a deferred theme applier is a flash of the wrong theme on every
  navigation for every dark-mode visitor.
- `site.js` must never gain a top-level `export`. The Uno app's
  `Templates/PostPreviewTemplate.html` loads it as a plain `<script>`.
- Filenames stay fixed and unhashed. `asp-append-version="true"` already
  cache-busts via query string, and MSBuild globs `wwwroot` at evaluation time,
  so a name that changes between builds goes missing from the publish output.
  Do not enable esbuild's `splitting`.

`npm run check:js` (`Scripts/check-bundles.mjs`) enforces all three.

## Contract with JavaScript

Renaming any of these silently breaks a feature — no error:

| Hook | Used by |
|---|---|
| `article.blog-post` | reading progress: page gate, and the element whose scroll progress is shown |
| `.site-header` | the reading progress bar is appended to it (top of the viewport when absent, as in the embed) |
| `.post-content` | TOC, heading anchors, code block headers, table wrapping |
| `h2/h3/h4` inside `.post-content` | TOC + heading anchors (`a.heading-anchor`; h1/h5/h6 ignored) |
| `pre` inside `.post-content` | upgraded to `.code-block` by `CodeBlocks.ts` (not `.mermaid`, not inside `.gist`) |
| `#toc-container` | TOC mount point; hidden until `.is-visible`, `.is-empty` when the post has fewer than two headings (the layout then drops the rail column) |
| `#toc-button`, `.toc.is-open`, `#toc-list`, `.toc__link.is-active` | Floating TOC button and flyout below `xl`, and the current-section marker |
| `#theme-dropdown`, `[data-theme-trigger]`, `[data-theme-menu]`, `[data-value]` | theme switcher |
| `#theme-icon use` | theme icon swap |
| `[data-nav-toggle]`, `#site-drawer`, `[data-nav-close]` | navigation pane (below `md`) |
| `#site-nav` | top nav row; targeted by the `<noscript>` fallback |
| `meta[name="theme-color"]` | rewritten by the theme switcher to match the chosen theme |
| `#back-to-top` + `.is-visible` | back-to-top control |
| `localStorage["ui-theme"]` | stored theme preference — changing the key resets everyone |
| `[data-comments-root]` + its `data-post-id` / `data-sort` / `data-page` / `data-page-size` / `data-total` / `data-turnstile-sitekey` / `data-highlight-comment` | comments hydration entry point |
| `[data-comments-list]`, `[data-comments-total]`, `[data-comments-empty]`, `[data-load-more]` | comment list, count and paging |
| `[data-comment-id]`, `[data-comment-replies]`, `[data-load-replies]` | per-comment identity and reply overflow |
| `[data-comment-upvote]` + `[data-upvote-count]`, `[data-comment-reply]`, `[data-comment-edit]`, `[data-comment-delete]`, `[data-comment-report]` | comment actions; reply and report are `hidden` until JS reveals them |
| `[data-comment-composer]`, `[data-comment-content]`, `[data-comment-counter]`, `[data-comment-submit]`, `[data-comment-status]`, `[data-comment-turnstile]`, `[data-comment-parent]`, `[data-comment-cancel-reply]`, `[data-comment-identity]`, `[data-comment-signout]` | composer; the form is `hidden` until JS reveals it |
| `[data-signin-dialog]` + `[data-signin-provider]` / `[data-signin-email]` / `[data-signin-send]` / `[data-signin-code]` / `[data-signin-verify]` / `[data-signin-error]` / `[data-signin-close]` | sign-in modal |
| `[data-report-dialog]` + `[data-report-reason]` / `[data-report-note]` / `[data-report-send]` / `[data-report-error]` | report modal |
| `.comment.is-highlighted`, `.comment.is-busy`, `.comments__sort-link.is-active` | comment state classes |
| `#comment-{guid}` | deep-link scroll target for `?comment={guid}` |
| `#supabase-config` (`type="application/json"`) | Supabase URL + publishable key handed to `comments.js` |
| `sessionStorage["mz-comment-draft"]` | write-then-auth draft; survives the OAuth redirect |
| `localStorage["mz-auth"]` (+ short-lived `mz-auth-code-verifier`) | supabase-js session store — changing the key signs everyone out |

`Scripts/site.ts` initialises `TableOfContents` **before** `HeadingLinks`,
because the TOC assigns the heading ids that HeadingLinks requires.

The 1280px breakpoint appears in `TableOfContents.ts` (`StackedBreakpoint`)
and as `mz.up(xl)` in `_article.scss` and `_toc.scss` — they must move
together.

## Rules

1. No Bootstrap classes. No `container-fluid`, `row`, `col-*`, `d-flex`, `mb-4`,
   `text-muted`, `btn-primary`, `card-body`, `badge bg-*`.
2. No hard-coded colours, sizes, radii or durations — use tokens.
3. All spacing on the 4px grid.
4. Every interactive control needs an accessible name.
5. Animation must respect `prefers-reduced-motion` (handled globally in `_base.scss`).
6. Icon-only controls need `aria-label`; decorative SVGs need `aria-hidden="true"`.
