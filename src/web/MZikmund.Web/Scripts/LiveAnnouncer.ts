let region: HTMLElement | null = null;

/**
 * Says something to screen readers without moving focus — the confirmation for
 * actions whose only visible feedback is an icon change ("Copied").
 */
export function announce(message: string): void {
	if (!region) {
		region = document.createElement('div');
		region.className = 'visually-hidden';
		region.setAttribute('role', 'status');
		region.setAttribute('aria-live', 'polite');
		document.body.appendChild(region);
	}

	// Cleared first so repeating the same message is announced again.
	region.textContent = '';
	const target = region;
	requestAnimationFrame(() => {
		target.textContent = message;
	});
}
