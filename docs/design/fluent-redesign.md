# Fluent redesign — design spec

The contract for the mzikmund.dev redesign. Phase 1 (foundation) is done and is
described here; phase 2 agents A, B and C restyle components against it.

Goal: the site should feel like a polished Windows 11 / WinUI 3 app translated
tastefully to the web — calm Mica-like background, layered cards, hairline
strokes, the Segoe UI Variable type ramp, restrained accent — while reading
better than the app would: bigger body text, a proper measure, generous rhythm.

Visual reference: `docs/design/fluent-foundation-preview.html` (run
`npm run build:css` first, then serve the repo root and open it; it has a
light/dark switch).

`docs/design-system.md` remains the reference for markup structure, the icon
sprite, the asset pipeline and the **JavaScript hook contract**. Where the two
disagree on tokens or visuals, this file wins.

## 1. Principles

1. **Content on layers.** Page = Mica base. Content sits on cards/layers with a
   1px stroke and a barely-there shadow. Depth comes from the stroke first, the
   shadow second. No floating cards on empty space, no heavy drop shadows.
2. **Quiet chrome, loud content.** Navigation, metadata and controls use the
   small end of the ramp and secondary text. Titles and article text get the room.
3. **One accent, used sparingly.** Accent marks the primary action, links, the
   selected nav item and focus within inputs. Never a large accent background
   (hero included), never accent text on an accent-subtle fill for body copy.
4. **Two radii.** 4px for controls, 8px for surfaces. Nothing else, except the
   documented exceptions in §5.
5. **SemiBold, never Bold.** Hierarchy comes from size and colour, then weight.
6. **Motion explains, never decorates.** Fast (≤ 250ms), decelerating entrances,
   and all of it off under `prefers-reduced-motion`.
7. **Tokens only.** No hard-coded colour, size, radius, shadow or duration in a
   component. If a token is missing, ask for one (see §10) rather than inventing a value.

## 2. Files and ownership

| File | Owner | Notes |
|---|---|---|
| `Styles/_tokens.scss` | foundation (frozen) | All `--mz-*` custom properties, light / dark / contrast / forced-colors |
| `Styles/_mixins.scss` | foundation (frozen) | Sass helpers — breakpoints, `type()`, `focus-ring()`, surfaces |
| `Styles/_base.scss`, `_fonts.scss`, `_layout.scss`, `_utilities.scss`, `_motion.scss` | foundation (frozen) | Reset, layout primitives, global motion |
| `components/_nav.scss`, `_footer.scss`, `_hero.scss` (`.hero`, `.page-header`) | **A** | plus `_Layout.cshtml`, `_BlogLayout.cshtml`, head partials, `Index.cshtml` |
| `components/_article.scss`, `_toc.scss`, `_comments.scss`, `_code.scss`, `.post-hero*` in `_hero.scss` | **B** | plus `Blog/Post`, `_PostContent`, `_PostHero` |
| `components/_card.scss`, `_controls.scss` | **C** | plus list partials, blog index/category/tag, Videos, Contact, Apps/*, Privacy, Error |

"Frozen" means: do not edit in phase 2. Cascade layers make that painless —
`@layer tokens, base, layout, components, utilities` — so anything in `base` or
`layout` can be overridden from a component file with a plain selector. Never
write `!important`.

`_hero.scss` is shared by A and B: A owns `.hero*` and `.page-header*`, B owns
`.post-hero*`. If either wants to avoid the shared file, move your block into a
new partial and add the `@use` to `site.scss` (one line each, at the matching
position).

Motion was split in phase 1: `_motion.scss` now holds only the page transition
and shared keyframes (`mz-rise-in`, `mz-fade-up`). Each component's motion lives
in a `// --- Motion ---` block at the **end of its own file**; keep it there.

Using the helpers in a component:

```scss
@use "../mixins" as mz;

@layer components {
  .thing {
    @include mz.surface-card;
    @include mz.type(subtitle);

    @include mz.up(md) { … }
    @include mz.hover { box-shadow: var(--mz-elev-card); }
  }
}
```

SCSS conventions: 2-space indent, CRLF, one blank line between rules, BEM-ish
class names (`block__element--modifier`), state classes `is-*`.

## 3. Tokens

### Surfaces

| Token | Mirrors (WinUI) | Use |
|---|---|---|
| `--mz-bg-base` | SolidBackgroundFillColorBase | The page. Mica stand-in. Set on `html` |
| `--mz-backdrop` | Mica tint | Fixed faint accent wash painted by `body::before`. Do not reuse elsewhere |
| `--mz-bg-secondary` | SolidBackgroundFillColorSecondary | Recessed areas: footer band, code block header, table header |
| `--mz-bg-tertiary` | SolidBackgroundFillColorTertiary | Inline code, subtle wells |
| `--mz-bg-elevated` | SolidBackgroundFillColorQuarternary | Opaque raised surfaces: dialogs, hover of acrylic controls |
| `--mz-layer` | LayerFillColorDefault | Translucent grouping region above the base: TOC rail, sidebars, author bio |
| `--mz-layer-alt` | LayerFillColorAlt | Content area inside a layer |
| `--mz-card` | CardBackgroundFillColorDefault | Cards. Opaque on purpose (images and Reveal sit on it) |
| `--mz-card-secondary` | CardBackgroundFillColorSecondary | Alternate rows, nested card regions |
| `--mz-acrylic` + `--mz-acrylic-blur` | AcrylicBackgroundFillColorDefault | Header, flyouts, drawer. Always paired with `backdrop-filter` |
| `--mz-smoke` | SmokeFillColorDefault | `::backdrop` of **modal** surfaces only (dialogs, mobile drawer) |

### Controls

| Token | Mirrors | Use |
|---|---|---|
| `--mz-control` / `-hover` / `-pressed` / `-disabled` | ControlFillColorDefault / Secondary / Tertiary / Disabled | Standard button and input fill by state |
| `--mz-control-input-active` | ControlFillColorInputActive | Focused text input fill |
| `--mz-subtle-hover` / `--mz-subtle-pressed` | SubtleFillColorSecondary / Tertiary | Hover/pressed fill for chrome-less things: nav items, subtle buttons, list rows, TOC links |
| `--mz-control-edge` | ControlElevationBorderBrush | `box-shadow` giving a standard control its raised edge (bottom in light, top in dark) |
| `--mz-accent-edge` | AccentControlElevationBorderBrush | Same for accent buttons |

### Text

| Token | Use | Contrast on base (light / dark) |
|---|---|---|
| `--mz-text-primary` | Headings, body | 15.7 / 16.3 |
| `--mz-text-secondary` | Leads, excerpts, supporting copy | 7.0 / 10.4 |
| `--mz-text-tertiary` | Metadata, timestamps, placeholders | 5.0 / 5.8 |
| `--mz-text-disabled` | Disabled only (exempt from contrast) | — |
| `--mz-text-on-accent` | Text/icons on `--mz-accent-fill`. **White in light, black in dark** | 6.3 / 11.7 |

Light secondary/tertiary are deliberately darker than Fluent's so both pass AA
as real text. All three pass on `--mz-card` and `--mz-bg-secondary` too.

### Accent

Windows 11 default blue. Ramp: `--mz-accent-light-3` `#99ebff`, `-light-2`
`#60cdff`, `-light-1` `#0093f9`, `--mz-accent` `#0078d4`, `-dark-1` `#005fb8`,
`-dark-2` `#003e92`, `-dark-3` `#001a68`. **Do not use the ramp directly** —
it does not theme. Use the applied tokens:

| Token | Light | Dark | Use |
|---|---|---|---|
| `--mz-accent-text` / `-hover` | dark-1 / dark-2 | light-2 / light-3 | Links, accent text, selected-item text |
| `--mz-accent-fill` / `-hover` / `-active` | dark-1, 90%, 80% | light-2, 90%, 80% | Primary button, selection indicator pill, progress, checked states |
| `--mz-accent-subtle` / `-strong` | 8% / 16% | 10% / 20% | Tinted backgrounds: selected row, badge, Reveal highlight |

Dark theme accent buttons are light blue with black text, as in Windows 11 —
always colour their content with `--mz-text-on-accent`, never `#fff`.

### Status

`--mz-success`, `--mz-caution`, `--mz-critical` (foreground: icon, label,
left border) with `--mz-success-bg`, `--mz-caution-bg`, `--mz-critical-bg`
(InfoBar-style fill). Body text on a `-bg` stays `--mz-text-primary`.

### Strokes

| Token | Use |
|---|---|
| `--mz-stroke-card` | 1px border of every card, layer and panel |
| `--mz-stroke-control` | 1px border of standard controls |
| `--mz-stroke-control-strong` | Input bottom edge at rest; checkbox/radio outline (≥ 3:1) |
| `--mz-stroke-divider` | `<hr>`, list separators, table rules, header bottom edge |
| `--mz-stroke-flyout` | Border of flyouts, menus, drawer, dialogs |
| `--mz-focus-outer` / `--mz-focus-inner` | Focus ring (see §7). Don't use for anything else |

### Elevation

Named for what a surface **is**. Every level is paired with a 1px stroke.

| Token | Use |
|---|---|
| `--mz-elev-control` | Small raised controls floating over content (back-to-top, image badges) |
| `--mz-elev-layer` | Cards and panels at rest |
| `--mz-elev-card` | Card on hover / lifted |
| `--mz-elev-tooltip` | Tooltips |
| `--mz-elev-flyout` | Menus, popovers, mobile drawer |
| `--mz-elev-dialog` | Modal dialogs |

Rules: a surface moves **one** level on hover at most; in-flow content never
uses flyout or dialog; nothing stacks two shadows; forced-colors sets them all
to `none`, so the stroke must be there to carry the shape.

### Typography

Stacks:

- `--mz-font-sans` — `"Segoe UI Variable Text", "Segoe UI Variable", "Segoe UI", "Inter Variable", system-ui, …` for UI and body.
- `--mz-font-display` — same with `"Segoe UI Variable Display"` first; Subtitle and larger (applied by `mz.type()`).
- `--mz-font-reading` — article body. **Sans** (= `--mz-font-sans`), decided deliberately: it matches the Fluent chrome, holds up next to dense inline code, and Segoe UI Variable Text is tuned for exactly this size. Readability comes from size (17→19px), 1.7 leading and the 42rem measure, not from a serif.
- `--mz-font-mono` — `"Cascadia Code", "Cascadia Mono", "JetBrains Mono Variable", …`. Ligatures are off globally.
- `--mz-font-serif` — removed in phase 3 together with Source Serif 4.

Inter is self-hosted as the non-Windows fallback and is **not preloaded**
anymore: on Windows it is never fetched.

Type ramp — always via `@include mz.type(<style>)` or the `.text-*` utility so
size, leading, weight and tracking travel together:

| Style | Token | Size (min → max) | Line height | Weight | Tracking | Fluent origin | Use |
|---|---|---|---|---|---|---|---|
| `caption` | `--mz-text-caption` | 13px | 1.4 | 400 | 0 | Caption 12 | Metadata, timestamps, badges, footer meta |
| `body-small` | `--mz-text-body-small` | 14px | 1.45 | 400 | 0 | Body 14 | Dense chrome: nav items, buttons, tags, TOC, form labels |
| `body` | `--mz-text-body` | 16px | 1.5 | 400 | 0 | Body (scaled) | Default. Card excerpts, comments, UI copy |
| `body-strong` | `--mz-text-body` | 16px | 1.5 | 600 | 0 | BodyStrong | Emphasised labels, card titles in dense lists |
| `body-large` | `--mz-text-body-large` | 18px | 1.5 | 400 | 0 | BodyLarge | Leads, hero intro, h4 |
| `reading` | `--mz-text-reading` | 17 → 19px | 1.7 | 400 | 0 | — | Article body only |
| `subtitle` | `--mz-text-subtitle` | 20 → 22px | 1.35 | 600 | 0 | Subtitle 20 | Card titles, h3, section sub-heads |
| `title` | `--mz-text-title` | 24 → 28px | 1.25 | 600 | -0.01em | Title 28 | Section titles, h2 |
| `title-large` | `--mz-text-title-large` | 30 → 40px | 1.15 | 600 | -0.015em | TitleLarge 40 | Page titles, post titles, h1 |
| `display` | `--mz-text-display` | 40 → 68px | 1.1 | 600 | -0.015em | Display 68 | Home hero only. One per page |

Rules: minimum text size 13px (12px only for uppercase overlines with
`--mz-tracking-wide`). Weights: 400 and 600; 500 (`--mz-weight-medium`) only
for selected nav items and buttons. Headings get `text-wrap: balance`,
paragraphs `text-wrap: pretty` (both global). Reading column: `--mz-measure`
(42rem ≈ 68ch at reading size; 46rem ≈ 74ch inside `.article-layout` from `xl`, where code needs the room and the column is centred anyway); short intros: `--mz-measure-narrow` (52ch).
Never let body text run wider than the measure, even on ultrawide.

### Spacing

4px grid. `--mz-space-half` 2, `-1` 4, `-2` 8, `-3` 12, `-4` 16, `-5` 24,
`-6` 32, `-7` 36, `-8` 48, `-9` 64, `-10` 96.

Semantic (fluid, prefer these for structure):

| Token | Range | Use |
|---|---|---|
| `--mz-gutter` | 16 → 48px | Page side padding (already in `.container`) |
| `--mz-section-gap` | 48 → 80px | Vertical padding between page sections (`.section`) |
| `--mz-card-padding` | 16 → 24px | Inside cards, panels, dialogs |
| `--mz-grid-gap` | 16 → 24px | Between cards in a grid |

Usage rules: 4 between an icon and its label; 8 between related inline items
(tags, meta items); 12 inside controls (horizontal padding) and between a
title and its meta; 16 between stacked elements inside a card; 24 between
blocks; 32–48 between groups; `--mz-section-gap` between sections. Use `gap`
on flex/grid parents instead of margins on children. No negative margins
except `.full-bleed`.

### Sizing

`--mz-container` 1200px (1312px from 1600px up), `--mz-container-narrow` 768px,
`--mz-container-wide` 1440px, `--mz-header-height` 56px,
`--mz-touch-target` 44px, `--mz-control-height` 36px (44px on
`pointer: coarse`), `--mz-control-height-sm` 28px (36px coarse),
`--mz-control-height-lg` 44px.

### Radius

| Token | Value | Use |
|---|---|---|
| `--mz-radius-control` | 4px | Buttons, inputs, tags, badges, nav items, list rows, inline code, focus ring |
| `--mz-radius-card` | 8px | Cards, panels, images in content, code blocks, InfoBars |
| `--mz-radius-overlay` | 8px | Flyouts, menus, dialogs, drawer |
| `--mz-radius-large` | 12px | Hero media only |
| `--mz-radius-pill` | 999px | Avatars, count bubbles, toggle tracks, the nav selection indicator. **Not** buttons or tags |

Nested radii: an image flush inside a card gets the card radius on the shared
corners only (`overflow: hidden` on the card is simplest).

### Motion

| Token | Value | Use |
|---|---|---|
| `--mz-ease-entrance` | `cubic-bezier(0, 0, 0, 1)` | Anything arriving |
| `--mz-ease-exit` | `cubic-bezier(1, 0, 1, 1)` | Anything leaving |
| `--mz-ease-standard` | `cubic-bezier(0.55, 0.55, 0, 1)` | State changes on an existing element |
| `--mz-duration-faster` | 83ms | Colour/opacity only |
| `--mz-duration-fast` | 167ms | Hover, press, exits |
| `--mz-duration-normal` | 250ms | Entrances, expand/collapse |
| `--mz-duration-slow` | 333ms | Page transition, large travel |
| `--mz-duration-slower` | 500ms | Full-surface moves (drawer on a large screen) |

Animate `opacity`, `transform`/`translate` and colours only. Hover feedback is
a fill or shadow change, not a scale; press is a 1px nudge or a fill change.
Reduced motion is handled globally in `_base.scss` — but never leave an element
at `opacity: 0` waiting for an animation outside a
`prefers-reduced-motion: no-preference` query.

### Legacy aliases (phase 2: migrate, then delete)

| Old | Use instead |
|---|---|
| `--mz-shimmer` | `--mz-subtle-hover` |
| `--mz-stroke-focus` | `--mz-focus-outer` (or just `mz.focus-ring`) |
| `--mz-font-serif` | `--mz-font-reading` for body text |
| `--mz-accent-light-*` / `--mz-accent-dark-*` used directly | the applied `--mz-accent-*` tokens |
| hover fills using `--mz-bg-secondary` | `--mz-control-hover` or `--mz-subtle-hover` |
| inline `rgb(0 0 0 / …)` control edges in `_controls.scss` | `--mz-control-edge` / `--mz-accent-edge` |

Whoever removes the last usage deletes the alias line in `_tokens.scss` — the
one sanctioned phase 2 edit to that file. `grep -rn "mz-shimmer" Styles` first.

## 4. Breakpoints and responsive rules

Mobile-first. Use `@include mz.up(<bp>)`; `mz.down()` only to scope a
small-screen-only pattern (the drawer).

| Name | Min width | Typical devices | What changes |
|---|---|---|---|
| (base) | 0 | Phones, 320px and up | Single column, drawer navigation, full-width buttons where it helps |
| `sm` | 40rem / 640 | Large phones landscape, small tablets | Two-column card grids appear on their own (auto-fill) |
| `md` | 48rem / 768 | Tablets | **Top nav bar replaces the drawer.** Matches `SiteNav.ts` |
| `lg` | 64rem / 1024 | Small laptops | Hero goes two-column, three-column grids |
| `xl` | 80rem / 1280 | Desktop | **Article gains the sticky TOC rail in the right margin; the article stays centred.** Matches `TableOfContents.ts` `StackedBreakpoint` |
| `xxl` | 100rem / 1600 | Large and ultrawide | Container widens to 1312px. Nothing else stretches |

Rules:

- The two JS-coupled breakpoints (`md`, `xl`) must move together with their
  scripts. Don't introduce other viewport breakpoints than the table's.
- Prefer intrinsic layout over breakpoints: `.card-grid` (auto-fill), `clamp()`,
  `flex-wrap`, and container queries (`container-type: inline-size`) for a
  component that lives in different column widths (cards especially).
- Must hold from **320px to 3840px** with no horizontal scroll. Tables and code
  scroll inside their own box. Long URLs break (`overflow-wrap` is global).
- Ultrawide: content stays in `.container`; the Mica backdrop fills the rest.
  Full-bleed bands (hero, footer) stretch their background, never their content.
- Respect safe areas (`.container` does; fixed elements — drawer, back-to-top —
  must add `env(safe-area-inset-*)` themselves).
- Use `svh`/`dvh` for full-height things, never `vh`.
- Touch: targets ≥ 44×44px on `pointer: coarse` (use `--mz-control-height`,
  which grows automatically, or `mz.touch-target`), ≥ 8px between adjacent
  targets, hover-only affordances must also be reachable by tap or focus
  (`mz.hover` keeps hover styles off touch devices).
- Zoom to 200% and 400% (reflow at 320 CSS px) must stay usable; sizes are in
  rem so they follow the user's font size.

## 5. Component guidelines

### Navigation (A) — NavigationView Top, with a drawer below `md`

Desktop (`md`+): a 56px sticky header on acrylic with a 1px
`--mz-stroke-divider` bottom edge. Brand left, nav items next to it, actions
(search if added, theme, RSS) right. Items are `body-small`, 36px tall, 12px
horizontal padding, 4px radius, `--mz-subtle-hover` on hover,
`--mz-subtle-pressed` on press. The current page is marked like a selected
NavigationViewItem: `--mz-text-primary` text plus a **3px × 16px accent pill**
(`--mz-accent-fill`, pill radius) centred under the label — not an underline
across the full width, not a filled tab. `aria-current="page"` drives it.

Mobile (< `md`): hamburger button (44×44) opens a **left pane / drawer**, like
NavigationView in LeftMinimal mode: acrylic, `--mz-stroke-flyout`,
`--mz-elev-flyout`, width `min(20rem, 85vw)`, full height, with
`--mz-smoke` behind it. Items are 44px tall rows with the accent pill on the
**left** edge (3px × 16px, vertically centred) for the current page. It slides
in from the left with `--mz-ease-entrance` / `--mz-duration-normal`.

Drawer accessibility (non-negotiable): the toggle is a `<button>` with
`aria-expanded` + `aria-controls`; opening moves focus into the drawer; focus
is contained while open (`<dialog>.showModal()` or `popover` + inert
background); Escape and scrim click close it and return focus to the toggle;
body scroll is locked while open; it works without JS (the existing
`<noscript>` fallback shows the nav inline). Keep the JS hooks
`[data-nav-toggle]` and `#site-nav` or update `SiteNav.ts` in the same change.
The existing popover gotchas in `docs/design-system.md` still apply.

Theme switcher: keep the `data-theme` mechanism and all its hooks
(`#theme-dropdown`, `[data-theme-trigger]`, `[data-theme-menu]`, `[data-value]`,
`#theme-icon`, `localStorage["ui-theme"]`). Style the menu as a MenuFlyout:
acrylic surface, 4px inner padding, 36px (44 coarse) items with 4px radius.
Consider `<meta name="theme-color">` per scheme (`#f3f3f3` / `#202020`).

Footer: recessed band (`--mz-bg-secondary` or transparent with a divider),
`caption`/`body-small` text in secondary colour, 44px social targets.

### Hero and page headers (A)

No accent-coloured or gradient-heavy hero: the backdrop already carries the
tint. `display` for the name on the home page only, `body-large` secondary
lead capped at `--mz-measure-narrow`, one accent button + one standard button.
Other pages use `.page-header` with `title-large`.

### Cards (C)

`mz.surface-card`: `--mz-card`, 1px `--mz-stroke-card`, 8px radius,
`--mz-elev-layer`, padding `--mz-card-padding`. Media sits flush at the top
with a fixed `aspect-ratio` and `object-fit: cover`. Title `subtitle` (clamp to
2–3 lines with `mz.line-clamp`), excerpt `body` in secondary, meta `caption` in
tertiary. Interactive cards: on hover the shadow steps to `--mz-elev-card`
and the stroke may firm up; **no translate/scale lift larger than 2px**. The
whole card is one link (`.card__link::after` stretch) with the focus ring on
the card (`:has(:focus-visible)` or `:focus-within`). Keep the Reveal highlight
subtle or drop it — never both Reveal and a lift. List rows (taxonomy, compact
lists) are not cards: transparent rows with `--mz-subtle-hover` and 4px radius.

### Buttons (C)

One base `.btn` + exactly one variant. Height `--mz-control-height`, padding
`0 var(--mz-space-3)` (lg: `0 var(--mz-space-5)`), 4px radius, `body-small`
with weight 400 (600 for accent is acceptable), icon gap 8px.

| Variant | Rest | Hover | Pressed | Disabled |
|---|---|---|---|---|
| `--accent` | `--mz-accent-fill`, `--mz-text-on-accent`, `--mz-accent-edge` | `-fill-hover` | `-fill-active`, no edge | `--mz-control-disabled` fill, `--mz-text-disabled` |
| `--standard` | `mz.surface-control` | `--mz-control-hover` | `--mz-control-pressed`, text secondary, no edge | same as above |
| `--subtle` | transparent | `--mz-subtle-hover` | `--mz-subtle-pressed` | text disabled |
| `--accent-subtle` (link-like) | transparent, `--mz-accent-text` | `--mz-accent-subtle` | `--mz-accent-subtle-strong` | text disabled |

One accent button per view region. Icon-only buttons are square
(`--mz-control-height`) with an `aria-label`.

### Inputs (C, used by B in comments)

TextBox look: `--mz-control` fill, 1px `--mz-stroke-control` with the
**bottom** edge in `--mz-stroke-control-strong`, 4px radius, height
`--mz-control-height`, 12px horizontal padding, `body` text (≥ 16px so iOS
does not zoom). Hover: `--mz-control-hover`. Focus: fill
`--mz-control-input-active` and a **2px `--mz-accent-fill` bottom border** —
the input keeps this instead of the global double ring (see the specimen's
`.spec-input` for a minimal version; it must still be obvious in forced
colours, so keep an `outline` there). Labels are visible `<label>`s above the
field in `body-small`; errors use `--mz-critical` text plus an icon, linked
with `aria-describedby`. Checkbox/radio/toggle: native controls with
`accent-color` (already set globally) are fine.

### Badges and tags (C)

4px radius, `caption`, 24px tall (wrap in a 44px target when tappable on
touch). Neutral: `--mz-subtle-hover` fill + secondary text. Accent:
`--mz-accent-subtle` fill + `--mz-accent-text`. Counters use the pill radius.

### Article (B)

`.prose`: `mz.type(reading)` in `--mz-font-reading`, column `--mz-measure`.
Headings in `--mz-font-display`: h2 `title`, h3 `subtitle`, h4 `body-large`
semibold; space above a heading ≈ 2× the space below it. Paragraph spacing
1.25em. Links underlined (1px, offset) in `--mz-accent-text`. Inline code:
`--mz-bg-tertiary` fill, 1px `--mz-stroke-card`, 4px radius, 0.9em. Code
blocks: 8px radius, 1px stroke, `--mz-elev-layer` at most, horizontal scroll
inside, and flush with the text column's edges (never wider, never narrower,
so nothing protrudes); a header strip in `--mz-bg-secondary` with language label and a
subtle copy button. Blockquote: 3px `--mz-accent-fill` left bar, secondary
text, no italics wall. Admonitions/notes: InfoBar style with the status tokens.
Tables: scroll wrapper, `--mz-bg-secondary` header row, divider rules, 8/12px
cell padding. Images: 8px radius, centred, captions in `caption` tertiary;
may break out like code. TOC: `--mz-layer` rail at `xl`+, a collapsed
`<details>`-style card above the article below it; items `body-small`,
`--mz-subtle-hover`, active item marked with the left accent pill. Comments:
plain rows separated by dividers rather than nested cards; composer uses the
input spec; dialogs use `--mz-bg-elevated`, `--mz-stroke-flyout`,
`--mz-elev-dialog`, 8px radius, `--mz-smoke` backdrop.

## 6. Themes

- Mechanism (unchanged, keep it): `theme-init.js` stamps `data-theme="light|dark"`
  on `<html>` before first paint; with no attribute (no JS) CSS follows
  `prefers-color-scheme`. Components never branch on the theme — they only
  consume tokens. If you find yourself writing `[data-theme="dark"]` in a
  component, a token is missing.
- `color-scheme` is set per theme, so native controls and scrollbars follow.
- `prefers-contrast: more`: strokes firm up to the strong stroke, secondary and
  tertiary text become primary, the backdrop wash is removed. Automatic.
- `forced-colors: active`: every token maps to a system colour, shadows and
  acrylic go away. Components must (1) keep a real `border` on every surface
  and control — fills vanish; (2) show selection/current state with a border,
  outline or text decoration, not fill alone; (3) use `currentColor` for SVG
  icons; (4) not use `forced-color-adjust: none` except on code syntax
  colours. Check with Edge DevTools → Rendering → emulate forced-colors.

## 7. Accessibility requirements

- Contrast: body text ≥ 4.5:1, large text (≥ 24px, or ≥ 18.66px semibold) ≥ 3:1,
  UI component boundaries and state indicators ≥ 3:1 — in **both** themes. The
  text tokens are pre-verified on base, card and secondary surfaces; any new
  pairing (text on a status fill, on an image, on acrylic) must be checked.
  Text over images needs a solid or scrim backing.
- Focus: always visible, never removed. The global `:focus-visible` gives the
  Fluent double ring — 2px `--mz-focus-outer` outline at 1px offset plus a 1px
  `--mz-focus-inner` inner ring via `box-shadow`. A component that sets its own
  `box-shadow` must restate the ring with
  `@include mz.focus-ring($shadow: <its shadow>)`. Clipped containers
  (`overflow: hidden`) need `outline-offset: -2px` on their children.
- Keyboard: everything reachable and operable; logical order = visual order;
  skip link stays first in `<body>`; Escape closes every overlay and returns focus.
- Targets: ≥ 44×44 CSS px on touch, ≥ 24×24 always, 8px apart.
- Semantics: one `<h1>` per page, no skipped heading levels, landmarks
  (`header`, `nav` with `aria-label`, `main`, `footer`), real `<button>`/`<a>`.
  Icon-only controls need `aria-label`; decorative SVG gets `aria-hidden="true"`.
- Motion: honour `prefers-reduced-motion` (global), no autoplaying motion
  longer than 5s, no parallax.
- Colour is never the only signal (links in prose are underlined; status has an
  icon or label).
- Forms: visible labels, errors announced (`aria-live="polite"` /
  `aria-describedby`), `autocomplete` attributes.
- Text resizes to 200% without loss; no fixed heights on text containers.

## 8. Per-agent guidance

### Agent A — chrome and home

Files: `components/_nav.scss`, `_footer.scss`, `.hero*`/`.page-header*` in
`_hero.scss`, `_Layout.cshtml`, `_BlogLayout.cshtml`, head partials,
`Index.cshtml`, `SiteNav.ts`/`ThemeSwitchManager.ts` if markup changes.

- Build the nav per §5 (top bar + accessible drawer). This is the piece that
  most sells "Windows 11 app"; spend the effort on the selection pill, the
  acrylic and the drawer behaviour.
- Header: acrylic needs content scrolling beneath it; keep `position: sticky`,
  `--mz-header-height`, and `view-transition-name: site-header` (motion block).
- Keep the `data-theme` contract and all JS hooks listed in
  `docs/design-system.md` ("Contract with JavaScript").
- `body::before` paints the backdrop at `z-index: -1`; don't give `body` or
  `.site-main` an opaque background or it disappears.
- Home: hero per §5, then sections using `.section` + `.section-head` +
  `.card-grid`. You consume C's cards — coordinate on class names, don't fork them.

### Agent B — reading experience

Files: `components/_article.scss`, `_toc.scss`, `_comments.scss`, `_code.scss`,
`.post-hero*` in `_hero.scss`, `Blog/Post.cshtml`, `_PostContent`, `_PostHero`.

- Body is sans (`--mz-font-reading`, `mz.type(reading)`); `.prose` was already
  switched. Re-tune heading sizes/margins for the new ramp.
- `.article-layout` lives in the frozen `_layout.scss`; override from
  `_article.scss`/`_toc.scss` if you need a different split. Keep the `xl`
  breakpoint in sync with `TableOfContents.ts`.
- `_code.scss` defines its own `--mz-code-*` tokens with a duplicated dark
  block and two hard-coded colours — fold it into the same pattern as
  `_tokens.scss` (a mixin included twice), and give it a forced-colors answer.
- Comments reuse C's `.btn` and input styles; don't restyle buttons locally.
  Use the status tokens for errors and notices.
- `PostEmbed.cshtml` (the Uno app's WebView) loads the same CSS and `.prose` —
  check it still reads well without the site chrome.

### Agent C — cards, controls, list pages

Files: `components/_card.scss`, `_controls.scss`, list partials, blog
index/category/tag pages, Videos, Contact, Apps/*, Privacy, Error.

- Start with `_controls.scss` (buttons, inputs, badges, tags, pagination,
  icons): A and B depend on those class names. Keep the existing names
  (`.btn`, `.btn--accent|standard|subtle|accent-subtle`, `--sm|--lg`, `.badge`,
  `.tag`, `.icon`, `.pagination`, `.empty-state`) and add `.input`/`.field`
  for form controls.
- Replace the inline `rgb()` edges with `--mz-control-edge`/`--mz-accent-edge`
  and `--mz-shimmer` with `--mz-subtle-hover`.
- Cards per §5. Use a container query on `.card` for a horizontal variant in
  wide single-column lists rather than a viewport breakpoint.
- `.card-grid` is in the frozen layout file (min column 18.5rem → 1/2/3/4
  columns); override per page from your component file if a page needs another rhythm.
- Simple pages (Privacy, Error, Contact) use `.prose-page`; coordinate with B
  on `.prose` rather than duplicating prose styles.

## 9. Definition of done (every agent)

1. `npm run build` passes in `src/web/MZikmund.Web` with no Sass warnings.
2. No hard-coded colours/sizes/durations; no legacy aliases left in your files.
3. Checked at 320, 390, 768, 1024, 1280, 1920 and 2560+ px wide; no horizontal
   scroll; light, dark, forced-colors, and keyboard-only pass.
4. JS hooks intact (or scripts updated in the same change, `npm run typecheck` green).
5. `docs/design-system.md` updated where markup or class names changed.

## 10. Needing something from the foundation

If a token or mixin is missing, don't invent a local value. Define it in your
component as a **component-scoped** custom property derived from existing
tokens (`--card-media-ratio`, `--nav-pill-width` — no `--mz-` prefix), and
report it to the team lead if it should become global.
