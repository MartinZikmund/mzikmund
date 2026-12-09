/**
 * Client-side filter for a long server-rendered list (the tag index).
 *
 * Markup contract:
 *   [data-filter]                     root
 *   [data-filter-controls][hidden]    wrapper of the input, revealed here
 *   [data-filter-input]               the text input
 *   [data-filter-item="text"]         one per entry; `hidden` is toggled
 *   [data-filter-status]              live region, with data-filter-noun(-plural)
 *
 * Without JS the controls stay hidden and the full list is simply shown.
 */
export class ListFilter {
	public init(): void {
		document.querySelectorAll<HTMLElement>("[data-filter]").forEach(root => this.attach(root));
	}

	private attach(root: HTMLElement): void {
		const input = root.querySelector<HTMLInputElement>("[data-filter-input]");
		const status = root.querySelector<HTMLElement>("[data-filter-status]");
		const items = Array.from(root.querySelectorAll<HTMLElement>("[data-filter-item]"));
		if (!input || items.length === 0) {
			return;
		}

		const texts = items.map(item => this.normalize(item.dataset.filterItem ?? item.textContent ?? ""));
		const noun = status?.dataset.filterNoun ?? "item";
		const nounPlural = status?.dataset.filterNounPlural ?? `${noun}s`;
		const count = (n: number): string => `${n} ${n === 1 ? noun : nounPlural}`;

		const apply = (): void => {
			const query = this.normalize(input.value.trim());
			let visible = 0;
			items.forEach((item, i) => {
				const match = query === "" || texts[i].includes(query);
				item.hidden = !match;
				if (match) {
					visible++;
				}
			});

			if (!status) {
				return;
			}
			if (query === "") {
				status.textContent = count(items.length);
			} else if (visible === 0) {
				status.textContent = `No ${nounPlural} match “${input.value.trim()}”`;
			} else {
				status.textContent = `${visible} of ${count(items.length)}`;
			}
		};

		input.addEventListener("input", apply);
		// Escape clears the box, like a WinUI AutoSuggestBox.
		input.addEventListener("keydown", e => {
			if (e.key === "Escape" && input.value !== "") {
				input.value = "";
				apply();
			}
		});

		root.querySelector<HTMLElement>("[data-filter-controls]")?.removeAttribute("hidden");
		// The browser may restore a typed value on back navigation.
		if (input.value !== "") {
			apply();
		}
	}

	// Case- and diacritics-insensitive, so "cesky" finds "Česky".
	private normalize(value: string): string {
		return value.normalize("NFD").replace(/\p{Diacritic}/gu, "").toLowerCase();
	}
}
