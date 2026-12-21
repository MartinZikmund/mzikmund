/**
 * Counts one anonymous read of the post on this page.
 *
 * The post page and the app's embed page mark themselves with
 * data-view-post (and data-view-source="app" for the embed). Once the page
 * has been visible for a few seconds in total, a single navigator.sendBeacon
 * reports the post id and the source - nothing else. Prefetched and
 * prerendered pages, and background tabs closed unread, never send it. No
 * cookie or storage entry is written.
 *
 * Signed-in admins are skipped, and so is any page opened with ?views=off.
 */
export class ViewBeacon {
	private static readonly Endpoint = '/api/v1/views';

	private static readonly VisibleMs = 3000;

	private postId = '';
	private source = 'web';
	private visibleSince: number | null = null;
	private visibleTotal = 0;
	private timer: number | undefined;
	private sent = false;

	public init(): void {
		const marker = document.querySelector<HTMLElement>('[data-view-post]');
		const postId = marker?.dataset.viewPost;
		if (!marker || !postId || typeof navigator.sendBeacon !== 'function' || this.isOptedOut()) {
			return;
		}

		this.postId = postId;
		this.source = marker.dataset.viewSource === 'app' ? 'app' : 'web';

		document.addEventListener('visibilitychange', this.update);
		document.addEventListener('prerenderingchange', this.update);
		this.update();
	}

	private readonly update = (): void => {
		const now = performance.now();
		if (this.visibleSince !== null) {
			this.visibleTotal += now - this.visibleSince;
			this.visibleSince = null;
		}

		window.clearTimeout(this.timer);
		if (this.sent || !this.isVisible()) {
			return;
		}

		this.visibleSince = now;
		this.timer = window.setTimeout(() => this.send(), Math.max(0, ViewBeacon.VisibleMs - this.visibleTotal));
	};

	private send(): void {
		if (this.sent) {
			return;
		}

		this.sent = true;
		document.removeEventListener('visibilitychange', this.update);
		document.removeEventListener('prerenderingchange', this.update);

		const body = JSON.stringify({ postId: this.postId, source: this.source });
		navigator.sendBeacon(ViewBeacon.Endpoint, new Blob([body], { type: 'application/json' }));
	}

	private isVisible(): boolean {
		const prerendering = (document as Document & { prerendering?: boolean }).prerendering === true;
		return document.visibilityState === 'visible' && !prerendering;
	}

	private isOptedOut(): boolean {
		if (new URLSearchParams(window.location.search).get('views') === 'off') {
			return true;
		}

		// Same session SupabaseAuth.ts keeps; only read, never written.
		try {
			const session = JSON.parse(window.localStorage.getItem('mz-auth') ?? 'null') as
				{ user?: { app_metadata?: { role?: unknown } } } | null;
			return session?.user?.app_metadata?.role === 'admin';
		} catch {
			return false;
		}
	}
}
