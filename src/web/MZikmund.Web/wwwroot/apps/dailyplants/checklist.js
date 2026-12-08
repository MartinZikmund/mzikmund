// The tappable mini checklist on the Daily Plants showcase page.
(() => {
	const sheet = document.querySelector('[data-dp-checklist]');
	if (!sheet) {
		return;
	}

	const total = Number(sheet.dataset.total);
	const rows = [...sheet.querySelectorAll('[data-dp-row]')];
	const count = sheet.querySelector('[data-dp-count]');
	const bar = sheet.querySelector('[data-dp-bar]');
	const note = sheet.querySelector('[data-dp-note]');

	const render = () => {
		let done = 0;
		for (const row of rows) {
			const servings = Number(row.dataset.servings);
			const rowDone = Number(row.dataset.done);
			done += rowDone;
			row.querySelectorAll('.dp-dots i').forEach((dot, index) => dot.classList.toggle('is-on', index < rowDone));
			row.classList.toggle('is-done', rowDone === servings);
			row.querySelector('[data-dp-minus]').disabled = rowDone === 0;
			row.querySelector('[data-dp-plus]').disabled = rowDone === servings;
		}
		count.textContent = done;
		bar.style.width = `${(done * 100) / total}%`;
		note.hidden = done !== total;
	};

	sheet.addEventListener('click', event => {
		const button = event.target.closest('button');
		const row = button?.closest('[data-dp-row]');
		if (!row) {
			return;
		}
		const step = button.hasAttribute('data-dp-plus') ? 1 : -1;
		const next = Number(row.dataset.done) + step;
		row.dataset.done = Math.min(Number(row.dataset.servings), Math.max(0, next));
		render();
	});

	render();
})();
