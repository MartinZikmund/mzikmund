"""Render the Microsoft Store graphics from the HTML templates with headless Chrome.

Usage: python store-art/render.py
Captures are read from store-art/raw/ and output goes to store-art/out/ (git-ignored).
Set CHROME to the browser binary if it isn't in the usual place.
"""
import os
import shutil
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
OUT = HERE / "out"

CHROME_CANDIDATES = [
    os.environ.get("CHROME", ""),
    r"C:\Program Files\Google\Chrome\Application\chrome.exe",
    r"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
    "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome",
    "/Applications/Microsoft Edge.app/Contents/MacOS/Microsoft Edge",
    shutil.which("google-chrome") or "",
    shutil.which("chromium") or "",
]


def chrome() -> str:
    for candidate in CHROME_CANDIDATES:
        if candidate and Path(candidate).exists():
            return candidate
    sys.exit("Chrome or Edge not found; set CHROME to its path.")


def shot(page: str, query: str, size: tuple[int, int], name: str, transparent: bool = False) -> None:
    out = OUT / name
    out.parent.mkdir(parents=True, exist_ok=True)
    url = (HERE / page).as_uri() + "?" + query
    args = [chrome(), "--headless=new", "--disable-gpu", "--hide-scrollbars", "--force-device-scale-factor=1",
            "--allow-file-access-from-files", "--virtual-time-budget=4000",
            f"--window-size={size[0]},{size[1]}", f"--screenshot={out}"]
    if transparent:
        args.append("--default-background-color=00000000")
    subprocess.run(args + [url], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    print(out.relative_to(HERE))


def main() -> None:
    for s in (300, 150, 71):
        shot("tile.html", f"s={s}", (s, s), f"tile-{s}.png", transparent=True)
    shot("art.html", "kind=hero", (3840, 2160), "hero-16x9.png")
    shot("art.html", "kind=poster", (1440, 2160), "poster-2x3.png")
    shot("art.html", "kind=box", (2160, 2160), "box-1x1.png")
    for f in range(1, 9):
        shot("compose.html", f"f={f}", (3840, 2160), f"screenshot-{f}.png")


if __name__ == "__main__":
    main()
