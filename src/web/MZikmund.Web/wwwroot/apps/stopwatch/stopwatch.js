// Working miniature of the app on /Apps/Stopwatch, plus the accent picker.
(() => {
	const root = document.querySelector('.fsw');
	const demo = root?.querySelector('[data-fsw-demo]');
	if (!root || !demo) {
		return;
	}

	const mainText = demo.querySelector('[data-fsw-main]');
	const fractionText = demo.querySelector('[data-fsw-fraction]');
	const toggleButton = demo.querySelector('[data-fsw-toggle]');
	const lapButton = demo.querySelector('[data-fsw-lap]');
	const resetButton = demo.querySelector('[data-fsw-reset]');
	const lapsBody = demo.querySelector('[data-fsw-laps]');
	const averageText = demo.querySelector('[data-fsw-average]');

	// Same laps as the server-rendered table, oldest first, in milliseconds.
	let laps = [10610, 7920, 15520, 3720, 4510];
	let banked = laps.reduce((sum, lap) => sum + lap, 0);
	// Time already counted in recorded laps.
	let lapped = banked;
	let startedAt = null;
	let frame = 0;
	let lastShown = -1;

	const pad = value => String(value).padStart(2, '0');
	const elapsed = () => banked + (startedAt === null ? 0 : performance.now() - startedAt);

	const split = ms => {
		const hundredths = Math.floor(ms / 10);
		const seconds = Math.floor(hundredths / 100);
		return {
			main: `${pad(Math.floor(seconds / 3600))}:${pad(Math.floor(seconds / 60) % 60)}:${pad(seconds % 60)}`,
			fraction: pad(hundredths % 100),
			hundredths,
		};
	};

	const format = ms => {
		const parts = split(ms);
		return `${parts.main}.${parts.fraction}`;
	};

	const renderTime = () => {
		const parts = split(elapsed());
		if (parts.hundredths !== lastShown) {
			lastShown = parts.hundredths;
			mainText.textContent = parts.main;
			fractionText.textContent = parts.fraction;
		}
	};

	const renderLaps = () => {
		lapsBody.replaceChildren();

		if (laps.length === 0) {
			const row = lapsBody.insertRow();
			const cell = row.insertCell();
			cell.colSpan = 3;
			cell.className = 'fsw-laps__empty';
			cell.textContent = 'No laps yet. Start the clock and press the flag.';
			averageText.textContent = '';
			return;
		}

		const fastest = laps.length > 1 ? Math.min(...laps) : null;
		const slowest = laps.length > 1 ? Math.max(...laps) : null;
		const totals = [];
		laps.reduce((sum, lap, index) => (totals[index] = sum + lap), 0);

		for (let index = laps.length - 1; index >= 0; index--) {
			const row = lapsBody.insertRow();
			const header = document.createElement('th');
			header.scope = 'row';
			header.textContent = `${index + 1} `;

			const label = laps[index] === fastest ? 'Fastest' : laps[index] === slowest ? 'Slowest' : null;
			if (label) {
				const mark = document.createElement('span');
				mark.className = 'fsw-laps__mark';
				mark.textContent = label;
				header.append(mark);
			}

			row.append(header);
			row.insertCell().textContent = format(laps[index]);
			row.insertCell().textContent = format(totals[index]);
		}

		averageText.textContent = `Average: ${format(lapped / laps.length)}`;
	};

	const tick = () => {
		renderTime();
		frame = requestAnimationFrame(tick);
	};

	const setRunning = running => {
		if (running && startedAt === null) {
			startedAt = performance.now();
			frame = requestAnimationFrame(tick);
		} else if (!running && startedAt !== null) {
			banked = elapsed();
			startedAt = null;
			cancelAnimationFrame(frame);
		}

		demo.classList.toggle('is-running', running);
		toggleButton.setAttribute('aria-label', running ? 'Pause' : 'Start');
		lapButton.disabled = !running;
		renderTime();
	};

	toggleButton.addEventListener('click', () => setRunning(startedAt === null));

	lapButton.addEventListener('click', () => {
		const now = elapsed();
		laps.push(now - lapped);
		lapped = now;
		renderLaps();
	});

	resetButton.addEventListener('click', () => {
		setRunning(false);
		laps = [];
		banked = 0;
		lapped = 0;
		lastShown = -1;
		renderTime();
		renderLaps();
	});

	for (const swatch of root.querySelectorAll('[data-fsw-accent]')) {
		swatch.addEventListener('click', () => {
			root.dataset.accent = swatch.dataset.fswAccent;
			for (const other of root.querySelectorAll('[data-fsw-accent]')) {
				other.setAttribute('aria-pressed', String(other === swatch));
			}
		});
	}

	if (!matchMedia('(prefers-reduced-motion: reduce)').matches) {
		setRunning(true);
	}
})();
