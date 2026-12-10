// The embedding post sends { type: "mz-demo-theme", theme: "dark" | "light" } when its theme changes.
globalThis.mzDemos = {
	listenForTheme(callback) {
		window.addEventListener("message", (e) => {
			const data = e.data;
			if (data && data.type === "mz-demo-theme" && (data.theme === "dark" || data.theme === "light")) {
				callback(data.theme);
			}
		});
	},
};
