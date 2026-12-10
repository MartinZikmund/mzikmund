/**
 * Site search palette — Ctrl+K / Cmd+K, or "/" outside a text field.
 *
 * The palette is a modal <dialog>, so the platform supplies the focus trap,
 * Escape, the inert page and the return of focus. The input is an ARIA
 * combobox over a listbox: focus never leaves the input, and the highlighted
 * result is announced through aria-activedescendant.
 *
 * Enter on the query itself is not handled here at all: the input sits in a
 * plain GET form, so the browser goes to /search?q=… on its own. Without JS
 * the header button is just a link to that same page.
 *
 * Results are built with textContent only. Nothing from the API is ever parsed
 * as HTML, so a post title cannot inject markup.
 */

interface TextSegment {
	text: string;
	isMatch: boolean;
}

interface SearchResult {
	kind: "Post" | "App";
	title: string;
	titleSegments: TextSegment[];
	url: string;
	publishedDate: string | null;
	category: string | null;
	excerpt: TextSegment[];
}

interface SearchTopic {
	kind: "Tag" | "Category";
	displayName: string;
	url: string;
	postCount: number;
}

interface SearchResponse {
	query: string;
	totalCount: number;
	results: SearchResult[];
	topics: SearchTopic[];
}

const Endpoint = "/api/v1/search";
const ResultLimit = 6;
const DebounceMs = 150;
const SvgNamespace = "http://www.w3.org/2000/svg";

export class SearchPalette {
	private dialog: HTMLDialogElement | null = null;
	private input: HTMLInputElement | null = null;
	private results: HTMLElement | null = null;
	private status: HTMLElement | null = null;
	private idleStatus = "";

	private options: HTMLAnchorElement[] = [];
	private activeIndex = -1;
	private debounceTimer: number | undefined;
	private request: AbortController | null = null;
	private readonly dateFormat = new Intl.DateTimeFormat("en", { year: "numeric", month: "short", day: "numeric" });

	public init(): void {
		if (document.readyState === "loading") {
			document.addEventListener("DOMContentLoaded", () => this.initialize());
		} else {
			this.initialize();
		}
	}

	private initialize(): void {
		this.dialog = document.getElementById("search-palette") as HTMLDialogElement | null;
		this.input = this.dialog?.querySelector<HTMLInputElement>("[data-search-input]") ?? null;
		this.results = this.dialog?.querySelector<HTMLElement>("[data-search-results]") ?? null;
		this.status = this.dialog?.querySelector<HTMLElement>("[data-search-status]") ?? null;
		const { dialog, input } = this;
		if (!dialog || !input || !this.results || typeof dialog.showModal !== "function") {
			return;
		}

		this.idleStatus = this.status?.textContent ?? "";

		document.querySelectorAll<HTMLElement>("[data-search-open]").forEach(opener => {
			opener.addEventListener("click", e => {
				// Leave modified clicks alone: "open in new tab" should still reach /search.
				if (e.ctrlKey || e.metaKey || e.shiftKey || e.altKey) {
					return;
				}
				e.preventDefault();
				this.open();
			});
		});

		document.addEventListener("keydown", e => this.onGlobalKeyDown(e));

		input.addEventListener("input", () => this.onInput());
		input.addEventListener("keydown", e => this.onInputKeyDown(e));

		dialog.querySelector("[data-search-close]")?.addEventListener("click", () => dialog.close());

		// The pane fills the dialog box, so only a scrim click targets the dialog itself.
		dialog.addEventListener("click", e => {
			if (e.target === dialog) {
				dialog.close();
			}
		});

		dialog.addEventListener("close", () => this.reset());

		// A page restored from the back/forward cache would come back with the palette open.
		window.addEventListener("pageshow", e => {
			if (e.persisted && dialog.open) {
				dialog.close();
			}
		});
	}

	private onGlobalKeyDown(e: KeyboardEvent): void {
		const isShortcut = (e.ctrlKey || e.metaKey) && !e.altKey && !e.shiftKey && e.key.toLowerCase() === "k";
		const isSlash = e.key === "/" && !e.ctrlKey && !e.metaKey && !e.altKey && !this.isTyping(e.target);
		if (!isShortcut && !isSlash) {
			return;
		}

		if (this.dialog?.open) {
			if (isShortcut) {
				e.preventDefault();
				this.dialog.close();
			}
			return;
		}

		if (this.open()) {
			e.preventDefault();
		}
	}

	private isTyping(target: EventTarget | null): boolean {
		return target instanceof HTMLElement
			&& (target.isContentEditable || target.matches("input, textarea, select"));
	}

	private open(): boolean {
		const { dialog, input } = this;
		if (!dialog || !input || dialog.open) {
			return false;
		}

		// The navigation pane makes way; any other modal (sign-in, report) keeps the stage.
		for (const other of Array.from(document.querySelectorAll<HTMLDialogElement>("dialog[open]"))) {
			if (other.id !== "site-drawer") {
				return false;
			}
			other.close();
		}

		dialog.showModal();
		input.focus();
		return true;
	}

	private reset(): void {
		window.clearTimeout(this.debounceTimer);
		this.request?.abort();
		this.request = null;
		if (this.input) {
			this.input.value = "";
		}
		this.render(null);
	}

	private onInput(): void {
		window.clearTimeout(this.debounceTimer);
		const query = this.input?.value.trim() ?? "";
		if (query === "") {
			this.request?.abort();
			this.render(null);
			return;
		}
		this.debounceTimer = window.setTimeout(() => void this.search(query), DebounceMs);
	}

	private async search(query: string): Promise<void> {
		this.request?.abort();
		const request = new AbortController();
		this.request = request;

		try {
			const response = await fetch(
				`${Endpoint}?q=${encodeURIComponent(query)}&limit=${ResultLimit}`,
				{ signal: request.signal, headers: { Accept: "application/json" } });
			if (!response.ok) {
				throw new Error(`Search failed with ${response.status}`);
			}
			const data = await response.json() as SearchResponse;
			if (this.request === request) {
				this.render(data);
			}
		} catch (error) {
			if (this.request === request && !(error instanceof DOMException && error.name === "AbortError")) {
				this.render(null, "Search is unavailable right now. Press Enter to open the results page.");
			}
		}
	}

	private onInputKeyDown(e: KeyboardEvent): void {
		switch (e.key) {
			case "ArrowDown":
				e.preventDefault();
				this.setActive(this.activeIndex + 1 >= this.options.length ? 0 : this.activeIndex + 1);
				break;
			case "ArrowUp":
				e.preventDefault();
				this.setActive(this.activeIndex <= 0 ? this.options.length - 1 : this.activeIndex - 1);
				break;
			case "Enter": {
				// With nothing highlighted the form submits to /search by itself.
				const active = this.options[this.activeIndex];
				if (active) {
					e.preventDefault();
					window.location.assign(active.href);
				}
				break;
			}
		}
	}

	private setActive(index: number): void {
		this.options[this.activeIndex]?.setAttribute("aria-selected", "false");
		this.activeIndex = index >= 0 && index < this.options.length ? index : -1;

		const active = this.options[this.activeIndex];
		if (active) {
			active.setAttribute("aria-selected", "true");
			active.scrollIntoView({ block: "nearest" });
			this.input?.setAttribute("aria-activedescendant", active.id);
		} else {
			this.input?.removeAttribute("aria-activedescendant");
		}
	}

	private render(data: SearchResponse | null, message?: string): void {
		const { results, input, status } = this;
		if (!results || !input) {
			return;
		}

		results.replaceChildren();
		this.options = [];
		this.setActive(-1);

		if (data) {
			if (data.topics.length > 0) {
				const row = this.createElement("div", "search-palette__topics");
				data.topics.forEach(topic => row.append(this.createTopic(topic)));
				results.append(this.createGroup("Tags and categories", row));
			}

			if (data.results.length > 0) {
				const list = this.createElement("div", "search-palette__list");
				data.results.forEach(result => list.append(this.createResult(result)));
				if (data.totalCount > data.results.length) {
					list.append(this.createSeeAll(data));
				}
				results.append(this.createGroup("Results", list));
			}
		}

		input.setAttribute("aria-expanded", String(this.options.length > 0));
		if (status) {
			status.textContent = message ?? this.describe(data);
			// The count is for screen readers; sighted visitors can see the list.
			status.classList.toggle("visually-hidden", !message && this.options.length > 0);
		}
	}

	private describe(data: SearchResponse | null): string {
		if (!data) {
			return this.idleStatus;
		}
		if (this.options.length === 0) {
			return `No results for “${data.query}”. Every word has to match, so try fewer words.`;
		}
		const topics = data.topics.length > 0 ? `, ${data.topics.length} ${data.topics.length === 1 ? "topic" : "topics"}` : "";
		return `${data.totalCount} ${data.totalCount === 1 ? "result" : "results"}${topics}`;
	}

	private createGroup(label: string, content: HTMLElement): HTMLElement {
		const group = this.createElement("div", "search-palette__group");
		group.setAttribute("role", "group");
		group.setAttribute("aria-label", label);
		const heading = this.createElement("div", "search-palette__group-label", label);
		heading.setAttribute("aria-hidden", "true");
		group.append(heading, content);
		return group;
	}

	private createOption(className: string, url: string): HTMLAnchorElement {
		const option = document.createElement("a");
		option.className = className;
		option.href = url;
		option.id = `search-option-${this.options.length}`;
		option.tabIndex = -1;
		option.setAttribute("role", "option");
		option.setAttribute("aria-selected", "false");

		const index = this.options.length;
		option.addEventListener("pointermove", () => {
			if (this.activeIndex !== index) {
				this.setActive(index);
			}
		});

		this.options.push(option);
		return option;
	}

	private createTopic(topic: SearchTopic): HTMLElement {
		const option = this.createOption("tag search-palette__topic", topic.url);
		option.append(
			this.createIcon(topic.kind === "Tag" ? "i-tag" : "i-folder2-open"),
			this.createElement("span", "visually-hidden", topic.kind === "Tag" ? "Tag: " : "Category: "),
			topic.displayName,
			this.createElement("span", "tag__count", String(topic.postCount)));
		return option;
	}

	private createResult(result: SearchResult): HTMLElement {
		const option = this.createOption("search-palette__option", result.url);

		const body = this.createElement("span", "search-palette__option-body");
		body.append(this.createSegments("search-palette__option-title", result.titleSegments));
		if (result.excerpt.length > 0) {
			body.append(this.createSegments("search-palette__option-excerpt", result.excerpt));
		}

		const meta = [
			result.kind === "App" ? "App" : null,
			result.publishedDate ? this.dateFormat.format(new Date(result.publishedDate)) : null,
			result.category,
		].filter((part): part is string => !!part);
		if (meta.length > 0) {
			body.append(this.createElement("span", "search-palette__option-meta", meta.join(" · ")));
		}

		option.append(this.createIcon(result.kind === "App" ? "i-grid" : "i-journal-text"), body);
		return option;
	}

	private createSeeAll(data: SearchResponse): HTMLElement {
		const option = this.createOption(
			"search-palette__option search-palette__option--all",
			`/search?q=${encodeURIComponent(data.query)}`);
		option.append(
			this.createIcon("i-search"),
			this.createElement("span", "search-palette__option-body", `See all ${data.totalCount} results`));
		return option;
	}

	private createSegments(className: string, segments: TextSegment[]): HTMLElement {
		const container = this.createElement("span", className);
		for (const segment of segments) {
			container.append(segment.isMatch ? this.createElement("mark", "", segment.text) : segment.text);
		}
		return container;
	}

	private createElement(tag: string, className: string, text?: string): HTMLElement {
		const element = document.createElement(tag);
		if (className) {
			element.className = className;
		}
		if (text !== undefined) {
			element.textContent = text;
		}
		return element;
	}

	private createIcon(id: string): SVGElement {
		const svg = document.createElementNS(SvgNamespace, "svg");
		svg.setAttribute("class", "icon");
		svg.setAttribute("aria-hidden", "true");
		const use = document.createElementNS(SvgNamespace, "use");
		use.setAttribute("href", `#${id}`);
		svg.append(use);
		return svg;
	}
}
