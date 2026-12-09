export interface TocItem {
	id: string;
	text: string;
	level: number;
	element: HTMLElement;
}

/**
 * Builds the article table of contents from the rendered post headings.
 *
 * Runs before HeadingLinks: it assigns ids to headings that lack them, and
 * HeadingLinks skips any heading without an id.
 */
export class TableOfContents {
	// Must match the xl breakpoint in _mixins.scss, where the TOC moves from an
	// flyout on a floating button to the right-hand rail.
	private static readonly StackedBreakpoint = "(max-width: 1279.98px)";

	// A one-entry table of contents is noise.
	// Keep in sync with MZikmund.Shared.Blog.TableOfContents, which renders .is-empty up front.
	private static readonly MinimumHeadings = 2;

	// How far below the sticky header a heading may be and still count as "reached".
	private static readonly ActivationSlack = 32;

	private tocContainer: HTMLElement | null = null;
	private contentContainer: HTMLElement | null = null;
	private tocList: HTMLElement | null = null;
	private flyoutButton: HTMLButtonElement | null = null;
	private activeItem: HTMLElement | null = null;
	private headings: TocItem[] = [];
	private mediaQuery: MediaQueryList | null = null;
	private scrollScheduled = false;
	private usedIds: Set<string> = new Set();

	public init(): void {
		if (document.readyState === 'loading') {
			document.addEventListener('DOMContentLoaded', () => this.initialize());
		} else {
			this.initialize();
		}
	}

	private initialize(): void {
		this.tocContainer = document.getElementById('toc-container');
		this.contentContainer = document.querySelector('.post-content');

		if (!this.tocContainer || !this.contentContainer) {
			return;
		}

		this.headings = this.extractHeadings();
		if (this.headings.length < TableOfContents.MinimumHeadings) {
			// Stays hidden, and the layout gives the rail column back to the article.
			this.tocContainer.classList.add('is-empty');
			return;
		}

		this.buildToc(this.headings);
		this.setupScrollSpy();
		this.setupNavigation();
		this.setupFlyout();

		this.tocContainer.classList.add('is-visible');
	}

	private extractHeadings(): TocItem[] {
		if (!this.contentContainer) {
			return [];
		}

		const headings: TocItem[] = [];
		const headingElements = this.contentContainer.querySelectorAll('h2, h3, h4');

		// First pass: reserve every id already present so generated ids cannot collide.
		headingElements.forEach((heading) => {
			const element = heading as HTMLElement;
			if (element.id) {
				this.usedIds.add(element.id);
			}
		});

		headingElements.forEach((heading) => {
			const element = heading as HTMLElement;
			if (!element.id) {
				element.id = this.generateId(element.textContent || '');
			}

			headings.push({
				id: element.id,
				text: (element.textContent || '').trim(),
				level: parseInt(element.tagName.substring(1)),
				element: element
			});
		});

		return headings;
	}

	private generateId(text: string): string {
		let baseId = text
			.toLowerCase()
			.replace(/[^\w\s-]/g, '')
			.replace(/\s+/g, '-')
			.replace(/--+/g, '-')
			.trim();

		// A leading digit makes `document.querySelector('#1-foo')` invalid, so prefix it.
		if (!baseId || /^\d/.test(baseId)) {
			baseId = `section-${baseId}`;
		}

		let id = baseId;
		let counter = 1;
		while (this.usedIds.has(id)) {
			id = `${baseId}-${counter}`;
			counter++;
		}
		this.usedIds.add(id);
		return id;
	}

	private buildToc(headings: TocItem[]): void {
		if (!this.tocContainer) {
			return;
		}

		const tocNav = document.createElement('nav');
		tocNav.className = 'toc__nav';
		tocNav.setAttribute('aria-label', 'Table of contents');

		const title = document.createElement('p');
		title.className = 'toc__title';
		title.textContent = 'On this page';
		tocNav.appendChild(title);

		this.tocList = document.createElement('ul');
		this.tocList.className = 'toc__list';
		this.tocList.id = 'toc-list';

		let currentList = this.tocList;
		let lastLevel = headings.length > 0 ? headings[0].level : 2;

		headings.forEach((heading) => {
			const listItem = document.createElement('li');
			listItem.className = `toc__item toc__item--${heading.level}`;

			const link = document.createElement('a');
			link.href = `#${heading.id}`;
			link.textContent = heading.text;
			link.className = 'toc__link';
			link.dataset.target = heading.id;

			listItem.appendChild(link);

			if (heading.level > lastLevel) {
				let levelsDown = heading.level - lastLevel;
				while (levelsDown > 0) {
					const nestedList = document.createElement('ul');
					nestedList.className = 'toc__list toc__list--nested';
					if (currentList.lastElementChild) {
						currentList.lastElementChild.appendChild(nestedList);
					} else {
						currentList.appendChild(nestedList);
					}
					currentList = nestedList;
					levelsDown--;
				}
			} else if (heading.level < lastLevel) {
				let levelsUp = lastLevel - heading.level;
				while (levelsUp > 0 && currentList.parentElement) {
					const parent = currentList.parentElement.closest('ul');
					if (parent && parent.classList.contains('toc__list')) {
						currentList = parent;
					}
					levelsUp--;
				}
			}

			currentList.appendChild(listItem);
			lastLevel = heading.level;
		});

		tocNav.appendChild(this.tocList);
		this.tocContainer.appendChild(tocNav);
	}

	/**
	 * Height of the sticky header, in real pixels.
	 *
	 * Measured from the element rather than derived from --mz-header-height:
	 * getPropertyValue returns the raw token ("3.5rem"), and converting it by
	 * multiplying by 16 would assume a 16px root font size — wrong for anyone
	 * who has changed their browser's default text size.
	 */
	private static headerOffset(): number {
		const header = document.querySelector<HTMLElement>('.site-header');
		// No header on the page (the embed view): nothing covers the top.
		return header ? Math.round(header.getBoundingClientRect().height) : 0;
	}

	/**
	 * The current section is the last heading that has scrolled up to the
	 * header. Measured on scroll rather than with an IntersectionObserver band:
	 * a fast scroll or a long section can skip a band entirely and leave the
	 * wrong entry marked.
	 */
	private setupScrollSpy(): void {
		const onScroll = () => {
			if (this.scrollScheduled) {
				return;
			}
			this.scrollScheduled = true;
			requestAnimationFrame(() => {
				this.scrollScheduled = false;
				this.updateActiveItem();
			});
		};

		window.addEventListener('scroll', onScroll, { passive: true });
		window.addEventListener('resize', onScroll, { passive: true });
		this.updateActiveItem();
	}

	private updateActiveItem(): void {
		const line = TableOfContents.headerOffset() + TableOfContents.ActivationSlack;
		let current: TocItem | null = null;

		for (const heading of this.headings) {
			if (heading.element.getBoundingClientRect().top <= line) {
				current = heading;
			} else {
				break;
			}
		}

		// At the very end of the page the last section may be too short to ever
		// reach the header.
		const atEnd = window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 2;
		if (atEnd && this.headings.length > 0 && this.isInView(this.headings[this.headings.length - 1].element)) {
			current = this.headings[this.headings.length - 1];
		}

		this.setActiveItem(current?.id ?? null);
	}

	private isInView(element: HTMLElement): boolean {
		const rect = element.getBoundingClientRect();
		return rect.top >= 0 && rect.top < window.innerHeight;
	}

	private setActiveItem(id: string | null): void {
		if (!this.tocList || this.activeItem?.dataset.target === (id ?? undefined)) {
			return;
		}

		if (this.activeItem) {
			this.activeItem.classList.remove('is-active');
			this.activeItem.removeAttribute('aria-current');
			this.activeItem = null;
		}

		if (!id) {
			return;
		}

		const link = this.tocList.querySelector<HTMLElement>(`[data-target="${CSS.escape(id)}"]`);
		if (!link) {
			return;
		}

		link.classList.add('is-active');
		link.setAttribute('aria-current', 'location');
		this.activeItem = link;
		this.keepInView(link);
	}

	/**
	 * Keeps the active entry visible inside the rail's own scroll box. Never
	 * scrollIntoView: that scrolls every ancestor, the page included, and on
	 * the stacked layout it would drag the reader back up to the list.
	 */
	private keepInView(link: HTMLElement): void {
		const scroller = this.tocList;
		if (!scroller || scroller.hidden || scroller.scrollHeight <= scroller.clientHeight) {
			return;
		}

		const linkRect = link.getBoundingClientRect();
		const boxRect = scroller.getBoundingClientRect();
		if (linkRect.top < boxRect.top) {
			scroller.scrollTop -= boxRect.top - linkRect.top;
		} else if (linkRect.bottom > boxRect.bottom) {
			scroller.scrollTop += linkRect.bottom - boxRect.bottom;
		}
	}

	private setupNavigation(): void {
		if (!this.tocList) {
			return;
		}

		this.tocList.addEventListener('click', (e) => {
			const link = (e.target as HTMLElement).closest('a');
			if (!(link instanceof HTMLAnchorElement)) {
				return;
			}

			const id = link.dataset.target;
			const targetElement = id ? document.getElementById(id) : null;
			if (!id || !targetElement) {
				return;
			}

			e.preventDefault();

			this.closeFlyout(false);

			const reduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
			// scroll-margin-top on prose headings supplies the header offset.
			targetElement.scrollIntoView({
				behavior: reduced ? 'auto' : 'smooth',
				block: 'start'
			});
			history.replaceState(null, '', `#${id}`);

			// Keyboard and screen-reader users continue from the section, not the TOC.
			targetElement.setAttribute('tabindex', '-1');
			targetElement.focus({ preventScroll: true });
		});
	}

	/** Below the rail breakpoint the list opens as a flyout from a floating button. */
	private setupFlyout(): void {
		const button = document.getElementById('toc-button');
		if (!(button instanceof HTMLButtonElement) || !this.tocContainer) {
			return;
		}

		this.flyoutButton = button;
		button.hidden = false;
		button.addEventListener('click', (e) => {
			if (this.tocContainer?.classList.contains('is-open')) {
				this.closeFlyout(false);
			} else {
				// detail is 0 for keyboard activation: only then does focus move into the list.
				this.openFlyout(e.detail === 0);
			}
		});

		document.addEventListener('keydown', (e) => {
			if (e.key === 'Escape' && this.tocContainer?.classList.contains('is-open')) {
				this.closeFlyout(true);
			}
		});

		document.addEventListener('pointerdown', (e) => {
			const target = e.target as Node;
			if (this.tocContainer?.classList.contains('is-open') &&
				!this.tocContainer.contains(target) && !button.contains(target)) {
				this.closeFlyout(false);
			}
		});

		this.mediaQuery = window.matchMedia(TableOfContents.StackedBreakpoint);
		this.mediaQuery.addEventListener('change', () => this.closeFlyout(false));
	}

	private openFlyout(moveFocus: boolean): void {
		if (!this.tocContainer || !this.flyoutButton) {
			return;
		}

		this.tocContainer.classList.add('is-open');
		this.flyoutButton.setAttribute('aria-expanded', 'true');
		if (moveFocus) {
			const current = this.tocList?.querySelector<HTMLElement>('.toc__link.is-active')
				?? this.tocList?.querySelector<HTMLElement>('.toc__link');
			current?.focus({ preventScroll: true });
		}
	}

	private closeFlyout(returnFocus: boolean): void {
		if (!this.tocContainer?.classList.contains('is-open') || !this.flyoutButton) {
			return;
		}

		this.tocContainer.classList.remove('is-open');
		this.flyoutButton.setAttribute('aria-expanded', 'false');
		if (returnFocus) {
			this.flyoutButton.focus();
		}
	}
}
