interface GoogleFundingChoices {
	callbackQueue: Array<(() => void) | Record<string, () => void>>;
	showRevocationMessage?: () => void;
}

declare global {
	interface Window {
		googlefc?: GoogleFundingChoices;
	}
}

/**
 * The footer's "Privacy and cookie settings" button reopens Google's consent message, replacing
 * the floating shield button that Google would otherwise pin over the page.
 * button[data-consent-settings][hidden] stays hidden when the consent script never loads
 * (blocked, or outside regions that need it), since it would do nothing.
 */
export class ConsentSettings {
	public init(): void {
		const buttons = document.querySelectorAll<HTMLButtonElement>("button[data-consent-settings]");
		if (buttons.length === 0) {
			return;
		}

		window.googlefc = window.googlefc ?? { callbackQueue: [] };
		window.googlefc.callbackQueue = window.googlefc.callbackQueue ?? [];
		window.googlefc.callbackQueue.push({
			CONSENT_API_READY: () => buttons.forEach(button => button.hidden = false),
		});

		buttons.forEach(button => button.addEventListener("click", () => {
			const googlefc = window.googlefc;
			if (googlefc?.showRevocationMessage) {
				googlefc.callbackQueue.push(googlefc.showRevocationMessage);
			}
		}));
	}
}
