import { announce } from "./LiveAnnouncer";

/**
 * Topic chips on the Speaking page. The chips are plain ?topic= links and the
 * server already hides non-matching talks, so this only saves the reload.
 *
 * Markup contract:
 *   [data-talk-filter][data-talk-total]  root
 *   a[data-topic][data-topic-name]       chip ("" = all), or a topic badge on a card
 *   [data-talk][data-talk-topics]        one per talk, space-separated slugs
 *   [data-talk-group]                    hidden when it has no visible talk,
 *     [data-talk-group-keep]             ...unless it should show [data-talk-empty] instead
 *   [data-talk-status]                   live status line
 */
export class TalkFilter {
	public init(): void {
		const root = document.querySelector<HTMLElement>("[data-talk-filter]");
		if (!root) {
			return;
		}

		const chips = Array.from(root.querySelectorAll<HTMLAnchorElement>(".speaking__filter a[data-topic]"));
		const talks = Array.from(root.querySelectorAll<HTMLElement>("[data-talk]"));
		const groups = Array.from(root.querySelectorAll<HTMLElement>("[data-talk-group]"));
		const status = root.querySelector<HTMLElement>("[data-talk-status]");
		const total = Number(root.dataset.talkTotal ?? talks.length);

		const apply = (slug: string, announceIt: boolean): void => {
			let visible = 0;
			talks.forEach(talk => {
				const match = slug === "" || (talk.dataset.talkTopics ?? "").split(" ").includes(slug);
				talk.hidden = !match;
				if (match) {
					visible++;
				}
			});

			groups.forEach(group => {
				const hasVisible = group.querySelector("[data-talk]:not([hidden])") !== null;
				if (group.hasAttribute("data-talk-group-keep")) {
					group.querySelector<HTMLElement>("[data-talk-empty]")?.toggleAttribute("hidden", hasVisible);
				} else {
					group.hidden = !hasVisible;
				}
			});

			let name = "";
			chips.forEach(chip => {
				const current = chip.dataset.topic === slug;
				if (current) {
					chip.setAttribute("aria-current", "true");
					name = chip.dataset.topicName ?? "";
				} else {
					chip.removeAttribute("aria-current");
				}
			});

			const message = slug === "" ? "" : `Showing ${visible} of ${total} talks about ${name}.`;
			if (status) {
				status.textContent = message;
			}
			if (announceIt) {
				announce(slug === "" ? `Showing all ${total} talks.` : message);
			}
		};

		const known = new Set(chips.map(chip => chip.dataset.topic ?? ""));
		const slugFromUrl = (): string => {
			const slug = (new URLSearchParams(window.location.search).get("topic") ?? "").trim().toLowerCase();
			return known.has(slug) ? slug : "";
		};

		root.addEventListener("click", e => {
			const link = (e.target as Element).closest<HTMLAnchorElement>("a[data-topic]");
			if (!link || e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) {
				return;
			}

			const slug = link.dataset.topic ?? "";
			if (!known.has(slug)) {
				return;
			}

			e.preventDefault();
			history.pushState(null, "", link.href);
			apply(slug, true);

			// A topic badge on a card may be far down the page: bring the chips back into view.
			if (!link.closest(".speaking__filter")) {
				chips.find(chip => chip.dataset.topic === slug)?.focus();
				root.scrollIntoView({ block: "start" });
			}
		});

		window.addEventListener("popstate", () => apply(slugFromUrl(), true));
	}
}
