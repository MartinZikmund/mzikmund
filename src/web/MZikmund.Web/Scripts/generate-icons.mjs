// Regenerates favicon.svg, favicon.ico and every PNG under wwwroot/img/icons from the Facet MZ mark.
// Needs @resvg/resvg-js and png-to-ico, which are deliberately NOT in package.json. Install them anywhere, then:
//   ICON_TOOLS=<folder with node_modules> node Scripts/generate-icons.mjs
import { createRequire } from "node:module";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const require = createRequire(path.join(process.env.ICON_TOOLS ?? process.cwd(), "x.js"));
const { Resvg } = require("@resvg/resvg-js");
const pngToIcoModule = require("png-to-ico");
const pngToIco = pngToIcoModule.default ?? pngToIcoModule;

const root = path.join(path.dirname(fileURLToPath(import.meta.url)), "..", "wwwroot");
const iconsDir = path.join(root, "img", "icons");
fs.mkdirSync(iconsDir, { recursive: true });

const M = "M1 2H12L29.5 26.3 47 2H60.3L29.5 44.8 12 20.5V66H1Z";
const Z = "M44.5 2H95L56.8 55H95V66H34.5L72.7 13H36.6Z";
const FOLD = "M95 2 56.8 55 34.5 66 72.7 13Z";

const palettes = {
  light: { m: ["#0a55b0", "#001a68"], z: ["#0093f9", "#0078d4", "#005fb8"], sh: "#000b2e" },
  tile: { m: ["#ffffff", "#e6f4fd"], z: ["#c9f4ff", "#99ebff", "#60cdff"], sh: "#003e92" },
};

// The 96x68 mark. Strokes on the masks thicken it a little; small sizes get more so they do not turn to mush.
function mark(p, { stroke = 1.6, shadow = true, css = "" } = {}) {
  const c = (cls, v) => (css ? `class="${cls}"` : `stop-color="${v}"`);
  return `
  <defs>
    <linearGradient id="mg" gradientUnits="userSpaceOnUse" x1="4" y1="2" x2="50" y2="62"><stop offset="0" ${c("m1", p.m[0])}/><stop offset="1" ${c("m2", p.m[1])}/></linearGradient>
    <linearGradient id="zg" gradientUnits="userSpaceOnUse" x1="42" y1="2" x2="92" y2="66"><stop offset="0" ${c("z1", p.z[0])}/><stop offset=".5" ${c("z2", p.z[1])}/><stop offset="1" ${c("z3", p.z[2])}/></linearGradient>
    <linearGradient id="fold" gradientUnits="userSpaceOnUse" x1="84" y1="8" x2="46" y2="60"><stop offset="0" stop-opacity=".26"/><stop offset=".45" stop-opacity=".08"/><stop offset="1" stop-opacity=".2"/></linearGradient>
    <filter id="blur" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="1.4"/></filter>
    <mask id="mm" maskUnits="userSpaceOnUse" x="0" y="0" width="96" height="68"><path d="${M}" fill="#fff" stroke="#fff" stroke-width="${stroke}" stroke-linejoin="round"/></mask>
    <mask id="zm" maskUnits="userSpaceOnUse" x="0" y="0" width="96" height="68"><path d="${Z}" fill="#fff" stroke="#fff" stroke-width="${stroke}" stroke-linejoin="round"/></mask>
  </defs>
  <g mask="url(#mm)">
    <path d="M0 0H96V68H0Z" fill="url(#mg)"/>${
      shadow
        ? `
    <path d="${Z}" ${css ? 'class="sh"' : `fill="${p.sh}"`} opacity=".42" transform="translate(.8 2.2)" filter="url(#blur)"/>`
        : ""
    }
  </g>
  <g mask="url(#zm)">
    <path d="M0 0H96V68H0Z" fill="url(#zg)"/>
    <path d="${FOLD}" fill="url(#fold)"/>
  </g>`;
}

const autoCss = `<style>.m1{stop-color:#0a55b0}.m2{stop-color:#001a68}.z1{stop-color:#0093f9}.z2{stop-color:#0078d4}.z3{stop-color:#005fb8}.sh{fill:#000b2e}@media (prefers-color-scheme:dark){.m1{stop-color:#ffffff}.m2{stop-color:#d3e9f8}.z1{stop-color:#99ebff}.z2{stop-color:#60cdff}.z3{stop-color:#0093f9}.sh{fill:#4a8fc9}}</style>`;

// Mark centred in a square so browsers do not squash it.
const square = (inner, size = 96) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${size} ${size}">${inner}</svg>`;
const centred = (p, o) => `<g transform="translate(0 14)">${mark(p, o)}</g>`;

const faviconSvg = square(`${autoCss}${centred(palettes.light, { shadow: false, stroke: 2.4, css: true })}`);

// Tile backgrounds: rounded ("any") or full bleed (maskable, apple, windows). The mark is 96x68, scaled to `ratio` of the width.
function tile({ rounded, ratio }) {
  const s = (64 * ratio) / 96;
  const x = (64 - 96 * s) / 2;
  const y = (64 - 68 * s) / 2;
  const bg = rounded ? `x="1" y="1" width="62" height="62" rx="14"` : `x="0" y="0" width="64" height="64"`;
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64">
  <defs>
    <linearGradient id="tile" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#0a84e0"/><stop offset=".5" stop-color="#005fb8"/><stop offset="1" stop-color="#003e92"/></linearGradient>
    <radialGradient id="glow" cx=".2" cy="0" r=".9"><stop offset="0" stop-color="#fff" stop-opacity=".22"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></radialGradient>
  </defs>
  <rect ${bg} fill="url(#tile)"/>
  <rect ${bg} fill="url(#glow)"/>
  <g transform="translate(${x} ${y}) scale(${s})">${mark(palettes.tile, { stroke: 2 })}</g>
</svg>`;
}

function png(svg, size) {
  return new Resvg(svg, { fitTo: { mode: "width", value: size }, font: { loadSystemFonts: false } }).render().asPng();
}
const write = (file, data) => fs.writeFileSync(file, data);

write(path.join(root, "favicon.svg"), faviconSvg);

// Small raster favicons: no blurred shadow, thicker strokes.
const smallFav = (size) => png(square(centred(palettes.light, { shadow: false, stroke: size <= 16 ? 3.2 : 2.4 })), size);
write(path.join(iconsDir, "favicon-16x16.png"), smallFav(16));
write(path.join(iconsDir, "favicon-32x32.png"), smallFav(32));
write(path.join(root, "favicon.ico"), await pngToIco([smallFav(16), smallFav(32), smallFav(48)]));

const bleed = tile({ rounded: false, ratio: 0.82 });
write(path.join(iconsDir, "apple-touch-icon.png"), png(bleed, 180));
for (const s of [70, 150, 310]) {
  write(path.join(iconsDir, `ms-icon-${s}x${s}.png`), png(bleed, s));
}

const any = tile({ rounded: true, ratio: 0.82 });
// 0.4 of the width is the radius of the maskable safe circle; the mark's half diagonal at this ratio stays inside it.
const maskable = tile({ rounded: false, ratio: 0.6 });
for (const s of [192, 512]) {
  write(path.join(iconsDir, `icon-${s}x${s}.png`), png(any, s));
  write(path.join(iconsDir, `icon-maskable-${s}x${s}.png`), png(maskable, s));
}
