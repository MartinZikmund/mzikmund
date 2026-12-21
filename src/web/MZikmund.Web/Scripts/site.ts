// Bundled to wwwroot/js/site.js as an ES module. Module scripts are deferred by
// default, which is what every module below already assumes.
import { ThemeSwitchManager } from "./ThemeSwitchManager";
import { SiteNav, BackToTop, ContentEnhancements } from "./SiteNav";
import { ConnectedAnimation, Reveal } from "./Motion";
import { ReadingProgressBar } from "./ReadingProgressBar";
import { TableOfContents } from "./TableOfContents";
import { HeadingLinks } from "./HeadingLinks";
import { CodeBlocks } from "./CodeBlocks";
import { ShareButtons } from "./ShareButtons";
import { ListFilter } from "./ListFilter";
import { SearchPalette } from "./SearchPalette";
import { TalkFilter } from "./TalkFilter";
import { CopyText } from "./CopyText";
import { AdSlots } from "./AdSlots";
import { DemoEmbeds } from "./DemoEmbeds";
import { ViewBeacon } from "./ViewBeacon";

// Wires up the theme flyout. The theme itself was already applied by
// theme-init.js, render-blocking, before first paint.
ThemeSwitchManager.init();

new SiteNav().init();
new BackToTop().init();
new ContentEnhancements().init();

// Fluent motion: connected animation between a card and its post, and the
// pointer-tracked Reveal highlight. Both are no-ops without support or when
// the visitor prefers reduced motion.
new ConnectedAnimation().init();
new Reveal().init();

new ReadingProgressBar().init();

// Order matters: TableOfContents assigns ids to headings that lack them, and
// HeadingLinks skips any heading without one.
new TableOfContents().init();
new HeadingLinks().init();

// Filter box on long lists (the tag index).
new ListFilter().init();

// Ctrl+K / "/" command palette over the search API.
new SearchPalette().init();
// Topic chips and the bio copy buttons on the Speaking page.
new TalkFilter().init();
new CopyText().init();

// Language label and copy button on each code block.
new CodeBlocks().init();

// Copy link and native share sheet on the post share row.
new ShareButtons().init();

// In-article ad slots: requested just before they scroll into view.
new AdSlots().init();

// Click-to-load Uno Platform WebAssembly demos in posts.
new DemoEmbeds().init();

// Anonymous read count on post pages and the app's embed page.
new ViewBeacon().init();
