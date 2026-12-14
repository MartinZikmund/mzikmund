# Store art

How the Microsoft Store screenshots and images are made. Everything lives in `store-art/`: the templates and the raw
captures are tracked, the renders in `out/` are git-ignored.

| File | Makes |
| --- | --- |
| `compose.html` | Screenshot frames, 3840 × 2160. `?f=1..8`; the caption and capture of each frame are in its `frames` array. |
| `art.html` | Key art. `?kind=hero` (3840 × 2160, no title), `poster` (1440 × 2160) or `box` (2160 × 2160). |
| `tile.html` | The app icon at any size. `?s=300`. |
| `raw/*.png` | Captures of the app, 2880 × 1620. |
| `render.py` | Renders the whole set into `out/` with headless Chrome. |

```bash
python store-art/render.py
```

The templates use the app's own fonts and icon from `src/app/MZikmund.App/Assets/`, so the art follows the app.

## Capturing

The captures come from the packaged Release build running in Windows Sandbox, so nothing from the desktop can end up
in them:

1. Publish the x64 layout and start it with `winapp run ... --on sandbox --detach`
   (see [windows-packaging.md](./windows-packaging.md)).
2. Size the window to 2898 × 1629 physical pixels with `SetWindowPos`. At the sandbox's 150 % scale that is a
   1920 × 1080 layout, and the capture without the invisible resize border is exactly 2880 × 1620.
3. Move around with `winapp ui invoke <AutomationId> --on sandbox -a MZikmund.App` (`NavHome`, `NavBlog`,
   `NavVideos`, `NavApps`, `NavSpeaking`, `NavSearch`, `SettingsItem`, `PostComments`) and capture with
   `winapp ui screenshot --on sandbox -a MZikmund.App --output <file>`.
4. The dark captures (`*-dark.png`) are taken after picking Dark in Settings.

The listing text that goes with the images is in [store-listing.md](./store-listing.md).
