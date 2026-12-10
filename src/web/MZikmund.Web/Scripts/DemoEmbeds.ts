/**
 * Click-to-load interactive demos (the [demo …] shortcode, see DemoShortcode.cs).
 *
 * The server renders a poster with a hidden "Run" button plus "Open in new tab"
 * and "View source" links, so without JS the links still work. Here the button is
 * revealed and, on click, swapped for a command bar and an iframe; nothing of the
 * WebAssembly app loads before that.
 *
 * Full screen takes the whole figure (command bar + frame), so the bar and its
 * Exit button stay on screen. Where element fullscreen is missing (iPhone Safari),
 * the same button expands the figure into a fixed overlay instead.
 *
 * Our own demos (data-demo-theme="true") get the page theme in the URL, and every
 * later theme change is posted into the frame so it follows the page live.
 */
export class DemoEmbeds {
	private readonly frames = new Map<HTMLIFrameElement, string>();
	private expanded: { embed: HTMLElement; button: HTMLButtonElement } | null = null;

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

		document.addEventListener('keydown', (e) => {
			if (e.key === 'Escape' && this.expanded) {
				this.collapse();
			}
		});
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

		embed.querySelector('.demo-embed__poster')?.remove();
		embed.classList.add('is-loaded');
		embed.append(this.commandBar(embed, title, url.toString()), frame);
		frame.focus();

		if (passesTheme) {
			this.frames.set(frame, url.origin);
		}
	}

	private commandBar(embed: HTMLElement, title: string, demoUrl: string): HTMLElement {
		const bar = document.createElement('div');
		bar.className = 'demo-embed__commandbar';
		bar.setAttribute('role', 'group');
		bar.setAttribute('aria-label', title);

		const label = document.createElement('span');
		label.className = 'demo-embed__commandbar-title';
		label.textContent = title;
		label.setAttribute('aria-hidden', 'true');

		const commands = document.createElement('div');
		commands.className = 'demo-embed__commands';

		const sourceCode = embed.dataset.demoSource;
		if (sourceCode) {
			commands.append(DemoEmbeds.link(sourceCode, 'code-slash', 'View source'));
		}
		commands.append(DemoEmbeds.link(demoUrl, 'box-arrow-up-right', 'Open in new tab'));

		const fullscreen = document.createElement('button');
		fullscreen.type = 'button';
		fullscreen.className = 'demo-embed__command demo-embed__fullscreen';
		DemoEmbeds.setFullscreenState(fullscreen, false);
		fullscreen.addEventListener('click', () => this.toggleFullscreen(embed, fullscreen));
		commands.append(fullscreen);

		// Covers Esc, the browser's own exit and the button alike.
		document.addEventListener('fullscreenchange', () => {
			const active = document.fullscreenElement === embed;
			if (fullscreen.getAttribute('aria-pressed') === String(active)) {
				return;
			}
			DemoEmbeds.setFullscreenState(fullscreen, active);
			if (!active) {
				fullscreen.focus();
			}
		});

		bar.append(label, commands);
		return bar;
	}

	private toggleFullscreen(embed: HTMLElement, button: HTMLButtonElement): void {
		if (document.fullscreenElement === embed) {
			document.exitFullscreen().catch(() => { /* already left */ });
			return;
		}

		if (this.expanded?.embed === embed) {
			this.collapse();
			return;
		}

		if (document.fullscreenEnabled && typeof embed.requestFullscreen === 'function') {
			embed.requestFullscreen().catch(() => this.expand(embed, button));
		} else {
			this.expand(embed, button);
		}
	}

	private expand(embed: HTMLElement, button: HTMLButtonElement): void {
		this.expanded = { embed, button };
		embed.classList.add('is-expanded');
		document.documentElement.classList.add('has-expanded-demo');
		DemoEmbeds.setFullscreenState(button, true);
	}

	private collapse(): void {
		if (!this.expanded) {
			return;
		}

		const { embed, button } = this.expanded;
		this.expanded = null;
		embed.classList.remove('is-expanded');
		document.documentElement.classList.remove('has-expanded-demo');
		DemoEmbeds.setFullscreenState(button, false);
		button.focus();
	}

	private static setFullscreenState(button: HTMLButtonElement, active: boolean): void {
		const text = active ? 'Exit full screen' : 'Full screen';
		button.setAttribute('aria-pressed', String(active));
		button.setAttribute('aria-label', text);
		button.title = text;
		button.innerHTML = DemoEmbeds.icon(active ? 'fullscreen-exit' : 'fullscreen') + `<span>${text}</span>`;
	}

	private static link(href: string, icon: string, text: string): HTMLAnchorElement {
		const link = document.createElement('a');
		link.className = 'demo-embed__command';
		link.href = href;
		link.target = '_blank';
		link.rel = 'noopener';
		link.title = text;
		link.setAttribute('aria-label', text);
		link.innerHTML = DemoEmbeds.icon(icon) + `<span>${text}</span>`;
		return link;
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
