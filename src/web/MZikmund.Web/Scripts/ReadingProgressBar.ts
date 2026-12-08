/**
 * Reading progress for a post: how far through the article body the reader is,
 * not how far down the page — comments and the footer do not count.
 *
 * The bar is scaled with a custom property rather than resized, so updating
 * it never triggers layout.
 */
export class ReadingProgressBar {
	private progressBar: HTMLElement | null = null;
	private article: HTMLElement | null = null;
	private scheduled = false;

	public init(): void {
		if (document.readyState === 'loading') {
			document.addEventListener('DOMContentLoaded', () => this.initialize());
		} else {
			this.initialize();
		}
	}

	private initialize(): void {
		// Post pages only.
		this.article = document.querySelector<HTMLElement>('article.blog-post');
		if (!this.article) {
			return;
		}

		this.createProgressBar();

		const onScroll = () => {
			if (this.scheduled) {
				return;
			}
			this.scheduled = true;
			requestAnimationFrame(() => {
				this.scheduled = false;
				this.updateProgress();
			});
		};

		window.addEventListener('scroll', onScroll, { passive: true });
		window.addEventListener('resize', onScroll, { passive: true });
		this.updateProgress();
	}

	private createProgressBar(): void {
		this.progressBar = document.createElement('div');
		this.progressBar.id = 'reading-progress-bar';
		this.progressBar.className = 'reading-progress';
		// Decorative: the scrollbar already tells assistive tech the position.
		this.progressBar.setAttribute('aria-hidden', 'true');

		// On the sticky header's bottom edge where there is one; otherwise (the
		// embed view) pinned to the top of the viewport by the stylesheet.
		const header = document.querySelector('.site-header');
		if (header) {
			header.appendChild(this.progressBar);
		} else {
			document.body.insertBefore(this.progressBar, document.body.firstChild);
		}
	}

	private updateProgress(): void {
		if (!this.progressBar || !this.article) {
			return;
		}

		// 0 when the article's top reaches the top of the viewport, 1 when its
		// bottom reaches the bottom of the viewport.
		const rect = this.article.getBoundingClientRect();
		const distance = rect.height - window.innerHeight;
		const progress = distance > 0 ? -rect.top / distance : (rect.top <= 0 ? 1 : 0);
		const clamped = Math.min(Math.max(progress, 0), 1);

		this.progressBar.style.setProperty('--progress', clamped.toFixed(4));
	}
}
