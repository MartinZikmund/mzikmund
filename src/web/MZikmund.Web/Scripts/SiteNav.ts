/**
 * Navigation pane for small screens — NavigationView in LeftMinimal mode.
 *
 * The pane is a modal <dialog>, so the platform supplies the focus trap, the
 * inert page behind it, Escape and the top layer. What is left for us: the
 * toggle's aria-expanded, closing on a scrim click, returning focus, and
 * getting out of the way when the viewport grows into the top-nav layout.
 * Scroll lock is CSS (`html:has(.site-drawer[open])`).
 */
export class SiteNav {
	private toggle: HTMLElement | null = null;
	private drawer: HTMLDialogElement | null = null;

	public init(): void {
		if (document.readyState === "loading") {
			document.addEventListener("DOMContentLoaded", () => this.initialize());
		} else {
			this.initialize();
		}
	}

	private initialize(): void {
		this.toggle = document.querySelector<HTMLElement>("[data-nav-toggle]");
		this.drawer = document.getElementById("site-drawer") as HTMLDialogElement | null;
		const { toggle, drawer } = this;
		if (!toggle || !drawer) {
			return;
		}

		toggle.addEventListener("click", () => drawer.open ? this.close() : this.open());

		drawer.querySelector("[data-nav-close]")?.addEventListener("click", () => this.close());

		// The pane fills the dialog box, so the dialog itself is only ever the
		// click target when the click landed on the scrim.
		drawer.addEventListener("click", e => {
			if (e.target === drawer) {
				this.close();
			}
		});

		// Fires for every way out: Escape, the close button, the scrim.
		drawer.addEventListener("close", () => {
			toggle.setAttribute("aria-expanded", "false");
			toggle.focus();
		});

		// Must match the md breakpoint in _mixins.scss.
		window.matchMedia("(min-width: 48rem)").addEventListener("change", e => {
			if (e.matches) {
				this.close();
			}
		});

		// A page restored from the back/forward cache would come back with
		// the pane still open over it.
		window.addEventListener("pageshow", e => {
			if (e.persisted) {
				this.close();
			}
		});
	}

	private open(): void {
		const { toggle, drawer } = this;
		if (!toggle || !drawer || drawer.open) {
			return;
		}
		if (typeof drawer.showModal === "function") {
			drawer.showModal();
		} else {
			drawer.setAttribute("open", "");
		}
		toggle.setAttribute("aria-expanded", "true");
		// Land on the current page's row rather than the close button.
		drawer.querySelector<HTMLElement>('[aria-current="page"]')?.focus();
	}

	private close(): void {
		const { toggle, drawer } = this;
		if (!toggle || !drawer || !drawer.open) {
			return;
		}
		if (typeof drawer.close === "function") {
			drawer.close();
		} else {
			drawer.removeAttribute("open");
			toggle.setAttribute("aria-expanded", "false");
			toggle.focus();
		}
	}
}

/** Floating back-to-top control (previously an inline script in Post.cshtml). */
export class BackToTop {
	public init(): void {
		if (document.readyState === "loading") {
			document.addEventListener("DOMContentLoaded", () => this.initialize());
		} else {
			this.initialize();
		}
	}

	private initialize(): void {
		const button = document.getElementById("back-to-top");
		if (!button) {
			return;
		}

		const update = () => button.classList.toggle("is-visible", window.scrollY > 400);
		window.addEventListener("scroll", update, { passive: true });
		update();

		button.addEventListener("click", () => {
			const reduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
			window.scrollTo({ top: 0, behavior: reduced ? "auto" : "smooth" });
		});
	}
}

/**
 * Post-processes rendered post HTML.
 *
 * Markdig emits bare <table> elements with no wrapper, so a wide table used
 * to force the whole page to scroll sideways. Wrapping each one lets it
 * scroll inside its own column instead.
 */
export class ContentEnhancements {
	public init(): void {
		if (document.readyState === "loading") {
			document.addEventListener("DOMContentLoaded", () => this.initialize());
		} else {
			this.initialize();
		}
	}

	private initialize(): void {
		const content = document.querySelector(".post-content");
		if (!content) {
			return;
		}

		content.querySelectorAll("table").forEach(table => {
			if (table.parentElement?.classList.contains("table-wrap")) {
				return;
			}
			const wrap = document.createElement("div");
			wrap.className = "table-wrap";
			table.parentNode?.insertBefore(wrap, table);
			wrap.appendChild(table);
		});

		// Bare autolinked URLs can be longer than the column is wide.
		content.querySelectorAll("a").forEach(link => {
			const text = link.textContent ?? "";
			if (/^https?:\/\//i.test(text) && !/\s/.test(text)) {
				link.classList.add("break-word");
			}
		});
	}
}
