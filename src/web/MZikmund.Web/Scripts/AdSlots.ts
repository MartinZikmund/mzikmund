/**
 * Lazy-loads the in-article ad slots rendered by InArticleAdInjector.
 *
 * A slot keeps its reserved height until it is requested, shortly before it
 * scrolls into view. One that can never fill - ad script blocked, slot hidden
 * by a content blocker, column too narrow - is collapsed instead of leaving a
 * labelled hole in the article. Unfilled slots collapse in CSS (_article.scss).
 *
 * Also keeps the floating buttons (back to top, contents) off the ads: while an
 * ad passes underneath them they step aside, so nothing covers an ad and
 * nobody taps one by accident.
 */
export class AdSlots {
	// Request roughly one screen ahead, so the ad is there on arrival.
	private static readonly RootMargin = "600px 0px";

	// In-article units need at least 250px of width.
	private static readonly MinWidth = 250;

	private static readonly CollapsedClass = "is-collapsed";

	// The strip at the bottom of the viewport where the floating buttons live.
	private static readonly FloatingZone = "-80% 0px 0px 0px";

	private static readonly FloatingZoneClass = "has-ad-under-floating-controls";

	public init(): void {
		if (document.readyState === 'loading') {
			document.addEventListener('DOMContentLoaded', () => this.initialize());
		} else {
			this.initialize();
		}
	}

	private initialize(): void {
		const slots = Array.from(document.querySelectorAll<HTMLElement>('[data-in-article-ad]'));
		if (!('IntersectionObserver' in window)) {
			slots.forEach(slot => this.collapse(slot));
			return;
		}

		this.guardFloatingControls([...slots, ...Array.from(document.querySelectorAll<HTMLElement>('.post-ad'))]);
		if (slots.length === 0) {
			return;
		}

		const observer = new IntersectionObserver((entries) => {
			for (const entry of entries) {
				if (entry.isIntersecting) {
					observer.unobserve(entry.target);
					this.request(entry.target as HTMLElement);
				}
			}
		}, { rootMargin: AdSlots.RootMargin });
		slots.forEach(slot => observer.observe(slot));

		// The ad script is async, so by window load it has either run or been blocked.
		const collapseIfBlocked = () => {
			if (this.isScriptLoaded()) {
				return;
			}

			observer.disconnect();
			slots.forEach(slot => this.collapse(slot));
		};
		if (document.readyState === 'complete') {
			collapseIfBlocked();
		} else {
			window.addEventListener('load', collapseIfBlocked, { once: true });
		}
	}

	private request(slot: HTMLElement): void {
		const unit = slot.querySelector<HTMLElement>('ins');
		if (!unit || slot.classList.contains(AdSlots.CollapsedClass)) {
			return;
		}

		// The ad script fills the first unclaimed ins.adsbygoogle on the page, so
		// the class goes on only now: exactly this slot is requested.
		unit.classList.add('adsbygoogle');
		if (getComputedStyle(unit).display === 'none' || unit.offsetWidth < AdSlots.MinWidth) {
			this.collapse(slot);
			return;
		}

		try {
			(window.adsbygoogle = window.adsbygoogle || []).push({});
		} catch {
			this.collapse(slot);
		}
	}

	private guardFloatingControls(ads: HTMLElement[]): void {
		const controls = Array.from(document.querySelectorAll<HTMLElement>('.back-to-top, .toc-button'));
		if (ads.length === 0 || controls.length === 0) {
			return;
		}

		const inZone = new Set<Element>();
		const observer = new IntersectionObserver((entries) => {
			for (const entry of entries) {
				if (entry.isIntersecting) {
					inZone.add(entry.target);
				} else {
					inZone.delete(entry.target);
				}
			}

			// On a wide screen the buttons sit beside the article, clear of any ad.
			const controlsStart = Math.min(...controls
				.map(control => control.getBoundingClientRect())
				.filter(rect => rect.width > 0)
				.map(rect => rect.left));
			const overlaps = Array.from(inZone).some(ad => {
				const rect = ad.getBoundingClientRect();
				return rect.height > 0 && rect.right > controlsStart;
			});
			document.documentElement.classList.toggle(AdSlots.FloatingZoneClass, overlaps);
		}, { rootMargin: AdSlots.FloatingZone });
		ads.forEach(ad => observer.observe(ad));
	}

	private isScriptLoaded(): boolean {
		const ads = window.adsbygoogle;
		return !!ads && !Array.isArray(ads) && ads.loaded === true;
	}

	private collapse(slot: HTMLElement): void {
		slot.classList.add(AdSlots.CollapsedClass);
	}
}

declare global {
	interface Window {
		adsbygoogle?: { push(request: object): void; loaded?: boolean } | object[];
	}
}
