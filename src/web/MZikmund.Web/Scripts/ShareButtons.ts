import { announce } from "./LiveAnnouncer";

/**
 * Progressive enhancement for the share row. The social links are plain
 * server-rendered anchors; this adds a working "Copy link" and, where the
 * browser has a native share sheet, a "Share…" button.
 */
export class ShareButtons {
	private static readonly FeedbackMs = 1500;

	public init(): void {
		if (document.readyState === 'loading') {
			document.addEventListener('DOMContentLoaded', () => this.initialize());
		} else {
			this.initialize();
		}
	}

	private initialize(): void {
		const row = document.querySelector<HTMLElement>('[data-share]');
		if (!row) {
			return;
		}

		const url = row.dataset.shareUrl || window.location.href;
		const title = row.dataset.shareTitle || document.title;

		const copy = row.querySelector<HTMLAnchorElement>('[data-share-copy]');
		if (copy && navigator.clipboard) {
			copy.addEventListener('click', (e) => {
				if (e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) {
					return;
				}

				e.preventDefault();
				navigator.clipboard.writeText(url).then(
					() => this.showCopied(copy),
					() => { /* permission denied: nothing useful to do */ }
				);
			});
		}

		if (typeof navigator.share === 'function') {
			this.addNativeShare(row, url, title);
		}
	}

	private addNativeShare(row: HTMLElement, url: string, title: string): void {
		const list = row.querySelector('ul');
		if (!list) {
			return;
		}

		const item = document.createElement('li');
		const button = document.createElement('button');
		button.type = 'button';
		button.className = 'btn btn--subtle btn--icon';
		button.setAttribute('aria-label', 'Share this post using your device');
		button.title = 'Share…';
		button.innerHTML = '<svg class="icon" aria-hidden="true"><use href="#i-share"></use></svg>';
		button.addEventListener('click', () => {
			navigator.share({ title, url }).catch(() => { /* dismissed by the user */ });
		});

		item.appendChild(button);
		list.appendChild(item);
	}

	private showCopied(anchor: HTMLElement): void {
		const use = anchor.querySelector('use');
		anchor.classList.add('is-copied');
		use?.setAttribute('href', '#i-check-lg');
		announce('Link copied to clipboard');

		setTimeout(() => {
			anchor.classList.remove('is-copied');
			use?.setAttribute('href', '#i-link-45deg');
		}, ShareButtons.FeedbackMs);
	}
}
