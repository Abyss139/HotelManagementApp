import paths from "./material-symbols.json";

// Google Material Symbols Outlined (material-symbols 0.51.0), Apache-2.0.
// The selected glyphs use optical size 20, weight 400 and a 960-unit SVG grid.
export function Icon({ name, filled = false }) {
  const path = (filled && paths[name + ".fill"]) || paths[name];
  return (
    <svg
      className="symbol"
      viewBox="0 0 960 960"
      fill="currentColor"
      aria-hidden="true"
      focusable="false"
    >
      <path d={path} />
    </svg>
  );
}
