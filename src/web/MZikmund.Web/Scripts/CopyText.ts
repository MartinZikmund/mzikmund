import { announce } from "./LiveAnnouncer";

/**
 * "Copy" buttons for blocks of text, such as the speaker bios.
 * button[data-copy-source="<id>"][hidden] copies the text of #id. The buttons
 * stay hidden without JS or a clipboard, where selecting the text still works.
 */
export class CopyText {
	private static readonly FeedbackMs = 1500;

	public init(): void {
		if (!navigator.clipboard) {
			return;
		}

		document.querySelectorAll<HTMLButtonElement>("button[data-copy-source]").forEach(button => {
			const source = document.getElementById(button.dataset.copySource ?? "");
			if (!source) {
				return;
			}

			button.hidden = false;
			button.addEventListener("click", () => {
				navigator.clipboard.writeText(source.textContent?.trim() ?? "").then(
					() => this.showCopied(button),
					() => announce("Copying failed. Select the text and copy it instead."));
			});
		});
	}

	private showCopied(button: HTMLButtonElement): void {
		const use = button.querySelector("use");
		const label = button.querySelector<HTMLElement>("[data-copy-label]");
		use?.setAttribute("href", "#i-check-lg");
		if (label) {
			label.textContent = "Copied";
		}
		announce("Copied to clipboard");

		setTimeout(() => {
			use?.setAttribute("href", "#i-copy");
			if (label) {
				label.textContent = "Copy";
			}
		}, CopyText.FeedbackMs);
	}
}
