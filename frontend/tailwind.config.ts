import type { Config } from "tailwindcss";

// Tailwind configuration. Tailwind works by scanning source files for class names and
// generating only the CSS actually used, which is why `content` below must list every
// folder containing markup — a file missing from it silently loses its styling.
const config: Config = {
  // Folders Tailwind scans for class names.
  content: [
    "./app/**/*.{ts,tsx}",
    "./components/**/*.{ts,tsx}"
  ],
  theme: {
    extend: {
      colors: {
        // The one custom colour in the theme, so "brand-600" is usable anywhere a Tailwind
        // colour is. Changing these five values re-skins the whole app.
        brand: {
          50: "#eef2ff",
          100: "#e0e7ff",
          500: "#4f46e5",
          600: "#4338ca",
          700: "#3730a3"
        }
      }
    }
  },
  plugins: []
};

export default config;
