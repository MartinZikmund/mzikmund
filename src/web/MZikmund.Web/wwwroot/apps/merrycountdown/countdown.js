// Live version of the app's wooden sign: sleeps left, plus a clock that runs until the number drops.
(() => {
	const sign = document.querySelector('[data-mc-sign]');
	if (!sign) {
		return;
	}

	const sleepsEl = sign.querySelector('[data-mc-sleeps]');
	const unitEl = sign.querySelector('[data-mc-unit]');
	const untilEl = sign.querySelector('[data-mc-until]');
	const clockEl = sign.querySelector('[data-mc-clock]');
	const digits = clockEl.querySelectorAll('i');

	// Like the app, Czech families get Christmas Eve as the big day by default.
	const eve = (navigator.language || '').toLowerCase().startsWith('cs');
	const bigDay = eve ? 24 : 25;
	const bigDayName = eve ? 'Christmas Eve' : 'Christmas Day';

	const tick = () => {
		const now = new Date();
		const today = new Date(now.getFullYear(), now.getMonth(), now.getDate());
		let target = new Date(now.getFullYear(), 11, bigDay);
		if (today > target) {
			target = new Date(now.getFullYear() + 1, 11, bigDay);
		}

		const sleeps = Math.round((target - today) / 86400000);
		if (sleeps === 0) {
			sleepsEl.textContent = '';
			unitEl.textContent = "It's today!";
			untilEl.textContent = 'Merry Christmas!';
			clockEl.hidden = true;
			sign.setAttribute('aria-label', `It's ${bigDayName}. Merry Christmas!`);
			return;
		}

		const tomorrow = new Date(now.getFullYear(), now.getMonth(), now.getDate() + 1);
		const left = Math.max(0, Math.floor((tomorrow - now) / 1000));
		const text = [Math.floor(left / 3600), Math.floor(left / 60) % 60, left % 60]
			.map(part => String(part).padStart(2, '0'))
			.join('');
		digits.forEach((digit, index) => {
			if (digit.textContent !== text[index]) {
				digit.textContent = text[index];
			}
		});

		sleepsEl.textContent = sleeps;
		unitEl.textContent = sleeps === 1 ? 'sleep' : 'sleeps';
		untilEl.textContent = sleeps === 1 ? `until ${bigDayName}` : `until it says ${sleeps - 1}`;
		clockEl.hidden = false;
		sign.setAttribute('aria-label', `${sleeps} ${sleeps === 1 ? 'sleep' : 'sleeps'} until ${bigDayName}`);
	};

	tick();
	setInterval(tick, 1000);
})();
