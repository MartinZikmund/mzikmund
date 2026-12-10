/**
 * Click-to-load interactive demos (the [demo …] shortcode, see DemoShortcode.cs).
 *
 * The server renders a poster with a hidden "Run" button and an "Open in new tab"
 * link, so without JS the link still works. Here the button is revealed and, on
 * click, swapped for an iframe; nothing of the WebAssembly app loads before that.
 *
 * Our own demos (data-demo-theme="true") get the page theme in the URL, and every
 * later theme change is posted into the frame so it follows the page live.
 */
export class DemoEmbeds {
	private readonly frames = new Map<HTMLIFrameElement, string>();

	public init(): void {
		if (document.readyState === 'loading') {
			document.addEventListener('DOMContentLoaded', () => this.initialize());
		} else {
			this.initialize();
		}
	}

	private initialize(): void {
		const embeds = document.querySelectorAll<HTMLElement>('.demo-embed[data-demo-src]');
		if (embeds.length === 0) {
			return;
		}

		embeds.forEach((embed) => {
			const run = embed.querySelector<HTMLButtonElement>('.demo-embed__run');
			if (!run) {
				return;
			}
			run.hidden = false;
			run.addEventListener('click', () => this.load(embed));
		});

		new MutationObserver(() => this.broadcastTheme())
			.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });
	}

	private static currentTheme(): string {
		return document.documentElement.getAttribute('data-theme') === 'dark' ? 'dark' : 'light';
	}

	private load(embed: HTMLElement): void {
		const source = embed.dataset.demoSrc;
		if (!source) {
			return;
		}

		const passesTheme = embed.dataset.demoTheme === 'true';
		const url = new URL(source, window.location.href);
		if (passesTheme) {
			url.searchParams.set('theme', DemoEmbeds.currentTheme());
		}

		const title = embed.dataset.demoTitle || 'Interactive demo';

		const frame = document.createElement('iframe');
		frame.className = 'demo-embed__frame';
		frame.src = url.toString();
		frame.title = title;
		frame.loading = 'lazy';
		frame.allow = 'fullscreen; clipboard-write';
		frame.allowFullscreen = true;
		// Same-origin stays on so the app can fetch its own files; it is a different origin from ours anyway.
		frame.setAttribute('sandbox', 'allow-scripts allow-same-origin allow-popups allow-popups-to-escape-sandbox');
		frame.referrerPolicy = 'strict-origin-when-cross-origin';

		const toolbar = document.createElement('div');
		toolbar.className = 'demo-embed__toolbar';

		const label = document.createElement('span');
		label.className = 'demo-embed__toolbar-title';
		label.textContent = title;

		const open = document.createElement('a');
		open.className = 'btn btn--subtle btn--sm';
		open.href = url.toString();
		open.target = '_blank';
		open.rel = 'noopener';
		open.innerHTML = DemoEmbeds.icon('box-arrow-up-right') + '<span>New tab</span>';
		open.setAttribute('aria-label', `Open ${title} in a new tab`);

		toolbar.append(label);
		if (document.fullscreenEnabled) {
			const fullscreen = document.createElement('button');
			fullscreen.type = 'button';
			fullscreen.className = 'btn btn--subtle btn--sm';
			fullscreen.innerHTML = DemoEmbeds.icon('arrows-fullscreen') + '<span>Full screen</span>';
			fullscreen.setAttribute('aria-label', `Show ${title} full screen`);
			fullscreen.addEventListener('click', () => frame.requestFullscreen().catch(() => { /* denied: nothing to do */ }));
			toolbar.append(fullscreen);
		}
		toolbar.append(open);

		embed.querySelector('.demo-embed__poster')?.remove();
		embed.classList.add('is-loaded');
		embed.append(toolbar, frame);
		frame.focus();

		if (passesTheme) {
			this.frames.set(frame, url.origin);
		}
	}

	private broadcastTheme(): void {
		const theme = DemoEmbeds.currentTheme();
		this.frames.forEach((origin, frame) => {
			frame.contentWindow?.postMessage({ type: 'mz-demo-theme', theme }, origin);
		});
	}

	private static icon(name: string): string {
		return `<svg class="icon" aria-hidden="true"><use href="#i-${name}"></use></svg>`;
	}
}
