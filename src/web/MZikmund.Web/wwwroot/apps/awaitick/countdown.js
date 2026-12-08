// Live countdown tiles on the Awaitick showcase page.
(() => {
	const tiles = [...document.querySelectorAll('.awaitick [data-aw-month]')].map(tile => ({
		month: Number(tile.dataset.awMonth) - 1,
		day: Number(tile.dataset.awDay),
		time: tile.querySelector('.aw-tile__time'),
		celebration: tile.querySelector('[data-aw="celebration"]'),
		parts: Object.fromEntries(
			['days', 'hours', 'minutes', 'seconds'].map(name => [name, tile.querySelector(`[data-aw="${name}"]`)])),
	}));

	if (tiles.length === 0) {
		return;
	}

	const pad = value => String(value).padStart(2, '0');

	const tick = () => {
		const now = new Date();
		for (const tile of tiles) {
			// Like the app: on the day itself the celebration message takes over.
			const isToday = now.getMonth() === tile.month && now.getDate() === tile.day;
			tile.time.hidden = isToday;
			tile.celebration.hidden = !isToday;
			if (isToday) {
				continue;
			}

			let target = new Date(now.getFullYear(), tile.month, tile.day);
			if (target < now) {
				target = new Date(now.getFullYear() + 1, tile.month, tile.day);
			}

			const seconds = Math.floor((target - now) / 1000);
			tile.parts.days.textContent = pad(Math.floor(seconds / 86400));
			tile.parts.hours.textContent = pad(Math.floor(seconds / 3600) % 24);
			tile.parts.minutes.textContent = pad(Math.floor(seconds / 60) % 60);
			tile.parts.seconds.textContent = pad(seconds % 60);
		}
	};

	tick();
	setInterval(tick, 1000);
})();
