(() => {
	const root = document.querySelector('[data-nac]');
	if (!root) {
		return;
	}

	root.classList.add('nac--js');

	const hands = {};
	root.querySelectorAll('[data-nac-hand]').forEach(hand => hands[hand.dataset.nacHand] = hand);
	const turn = (hand, degrees) => hand.setAttribute('transform', `rotate(${degrees.toFixed(2)} 440 440)`);

	const tick = () => {
		const now = new Date();
		const seconds = now.getSeconds();
		const minutes = now.getMinutes() + seconds / 60;
		const hours = (now.getHours() % 12) + minutes / 60;
		turn(hands.hour, hours * 30);
		turn(hands.minute, minutes * 6);
		turn(hands.second, seconds * 6);
	};

	tick();
	setInterval(tick, 1000);

	// Backdrops cross-fade between two stacked layers.
	const layers = [...root.querySelectorAll('[data-nac-photo]')];
	const thumbs = [...root.querySelectorAll('[data-nac-backdrop]')];
	let front = 0;
	let wanted = null;

	thumbs.forEach(thumb => thumb.addEventListener('click', () => {
		const url = thumb.dataset.nacBackdrop;
		thumbs.forEach(other => other.setAttribute('aria-pressed', String(other === thumb)));
		wanted = url;

		const image = new Image();
		image.onload = () => {
			// A slower earlier pick must not overwrite a later one.
			if (wanted !== url) {
				return;
			}

			const back = 1 - front;
			layers[back].style.backgroundImage = `url('${url}')`;
			layers[back].classList.add('is-active');
			layers[front].classList.remove('is-active');
			front = back;
		};
		image.src = url;
	}));

	root.querySelectorAll('[data-nac-range]').forEach(range => {
		const apply = () => root.style.setProperty(`--nac-${range.dataset.nacRange}-opacity`, range.value / 100);
		range.addEventListener('input', apply);
		apply();
	});

	const swatches = [...root.querySelectorAll('[data-nac-accent]')];
	swatches.forEach(swatch => swatch.addEventListener('click', () => {
		swatches.forEach(other => other.setAttribute('aria-pressed', String(other === swatch)));
		root.style.setProperty('--nac-accent', swatch.dataset.nacAccent);
	}));
})();
