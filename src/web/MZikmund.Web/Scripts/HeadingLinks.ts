import { announce } from "./LiveAnnouncer";

/**
 * Adds an anchor link to each article heading. It is a real link to the
 * section (so "copy link address" and middle-click work), and a plain click
 * also puts the URL on the clipboard.
 *
 * Depends on TableOfContents having run first — headings without an id are
 * skipped, and the TOC is what assigns them.
 */
export class HeadingLinks {
	private static readonly FeedbackMs = 1500;

	public init(): void {
		if (document.readyState === 'loading') {
			document.addEventListener('DOMContentLoaded', () => this.initialize());
		} else {
			this.initialize();
		}
	}

	private initialize(): void {
		const content = document.querySelector('.post-content');
		if (!content) {
			return;
		}

		content.querySelectorAll<HTMLElement>('h2, h3, h4').forEach((heading) => {
			if (!heading.id) {
				return;
			}

			const label = (heading.textContent || '').trim();

			const anchor = document.createElement('a');
			anchor.className = 'heading-anchor';
			anchor.href = `#${heading.id}`;
			anchor.setAttribute('aria-label', `Copy link to section: ${label}`);
			anchor.title = 'Copy link to this section';
			anchor.innerHTML = '<svg class="icon" aria-hidden="true"><use href="#i-link-45deg"></use></svg>';

			anchor.addEventListener('click', (e) => {
				// Modified clicks (new tab, etc.) and browsers without clipboard
				// access keep the link's normal behaviour.
				if (e.metaKey || e.ctrlKey || e.shiftKey || e.altKey || !navigator.clipboard) {
					return;
				}

				e.preventDefault();
				const url = `${window.location.origin}${window.location.pathname}${window.location.search}#${heading.id}`;
				history.replaceState(null, '', `#${heading.id}`);
				navigator.clipboard.writeText(url).then(
					() => this.showCopied(anchor),
					() => { /* permission denied: the address bar still has the link */ }
				);
			});

			heading.appendChild(anchor);
		});
	}

	private showCopied(anchor: HTMLElement): void {
		const use = anchor.querySelector('use');
		anchor.classList.add('is-copied');
		use?.setAttribute('href', '#i-check-lg');
		announce('Link copied to clipboard');

		setTimeout(() => {
			anchor.classList.remove('is-copied');
			use?.setAttribute('href', '#i-link-45deg');
		}, HeadingLinks.FeedbackMs);
	}
}
