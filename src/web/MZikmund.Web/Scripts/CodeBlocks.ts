import { announce } from "./LiveAnnouncer";

/**
 * Gives each code block in a post a header with its language and a copy button.
 *
 * Two shapes arrive from the server (see MarkdownConverter):
 *   <div class="csharp"><pre>…</pre></div>     highlighted by ColorCode
 *   <pre><code class="language-x">…</code></pre>   anything ColorCode has no grammar for
 *
 * Both end up as:
 *   <div class="code-block">
 *     <div class="code-block__header"><span>C#</span><button>Copy</button></div>
 *     …the original element…
 *   </div>
 *
 * Without this script the blocks still render as cards (see _code.scss).
 */
export class CodeBlocks {
	private static readonly FeedbackMs = 2000;

	private static readonly CopyIcon =
		'<svg class="icon" aria-hidden="true"><use href="#i-copy"></use></svg>';

	private static readonly CheckIcon =
		'<svg class="icon" aria-hidden="true"><use href="#i-check-lg"></use></svg>';

	// ColorCode class names and common fence names → what a reader calls it.
	private static readonly Names: Record<string, string> = {
		csharp: 'C#', cs: 'C#', fsharp: 'F#', vbnet: 'Visual Basic', vb: 'Visual Basic',
		cplusplus: 'C++', cpp: 'C++', c: 'C', java: 'Java', python: 'Python', php: 'PHP',
		xml: 'XML', xaml: 'XAML', html: 'HTML', cshtml: 'Razor', razor: 'Razor', aspx: 'ASP.NET',
		css: 'CSS', scss: 'SCSS', javascript: 'JavaScript', js: 'JavaScript',
		typescript: 'TypeScript', ts: 'TypeScript', json: 'JSON', yaml: 'YAML', yml: 'YAML',
		powershell: 'PowerShell', ps1: 'PowerShell', bash: 'Bash', sh: 'Shell', shell: 'Shell',
		cmd: 'Command Prompt', sql: 'SQL', markdown: 'Markdown', md: 'Markdown',
		diff: 'Diff', dockerfile: 'Dockerfile', text: 'Text', plaintext: 'Text', txt: 'Text'
	};

	public init(): void {
		if (document.readyState === 'loading') {
			document.addEventListener('DOMContentLoaded', () => this.initialize());
		} else {
			this.initialize();
		}
	}

	private initialize(): void {
		const content = document.querySelector('.post-content');
		if (!content) {
			return;
		}

		content.querySelectorAll<HTMLPreElement>('pre').forEach((pre) => {
			// Diagram sources and gists are not code blocks of ours.
			if (pre.classList.contains('mermaid') || pre.closest('.code-block, .gist')) {
				return;
			}
			this.upgrade(pre);
		});
	}

	private upgrade(pre: HTMLPreElement): void {
		const parent = pre.parentElement;
		const isColorCode = !!parent
			&& parent.tagName === 'DIV'
			&& parent.children.length === 1
			&& parent.classList.length > 0
			&& !parent.classList.contains('post-content');

		const root: HTMLElement = isColorCode ? parent! : pre;
		const language = isColorCode
			? parent!.classList[0]
			: this.fenceLanguage(pre.querySelector('code'));
		const name = this.displayName(language);

		const block = document.createElement('div');
		block.className = 'code-block';
		if (language) {
			block.dataset.language = language;
		}

		const header = document.createElement('div');
		header.className = 'code-block__header';

		const label = document.createElement('span');
		label.className = 'code-block__language';
		label.textContent = name;

		const copy = document.createElement('button');
		copy.type = 'button';
		copy.className = 'btn btn--subtle btn--sm code-block__copy';
		copy.setAttribute('aria-label', name === 'Code' ? 'Copy code' : `Copy ${name} code`);
		this.setCopyLabel(copy, false);
		copy.addEventListener('click', () => this.copy(pre, copy));

		// No clipboard outside a secure context: a button that cannot work is left out.
		if (navigator.clipboard) {
			header.append(label, copy);
		} else {
			header.append(label);
		}

		root.before(block);
		block.append(header, root);
	}

	private fenceLanguage(code: Element | null): string {
		const match = code?.className.match(/(?:^|\s)lang(?:uage)?-([\w#+-]+)/);
		return match ? match[1].toLowerCase() : '';
	}

	private displayName(language: string): string {
		if (!language) {
			return 'Code';
		}
		return CodeBlocks.Names[language.toLowerCase()] ?? language.charAt(0).toUpperCase() + language.slice(1);
	}

	private setCopyLabel(button: HTMLElement, copied: boolean): void {
		button.innerHTML = `${copied ? CodeBlocks.CheckIcon : CodeBlocks.CopyIcon}<span>${copied ? 'Copied' : 'Copy'}</span>`;
		button.classList.toggle('is-copied', copied);
	}

	private copy(pre: HTMLElement, button: HTMLElement): void {
		const text = (pre.textContent ?? '').replace(/\n$/, '');
		navigator.clipboard.writeText(text).then(
			() => {
				this.setCopyLabel(button, true);
				announce('Code copied to clipboard');
				setTimeout(() => this.setCopyLabel(button, false), CodeBlocks.FeedbackMs);
			},
			() => announce('Copying failed')
		);
	}
}
