/** @type {import('tailwindcss').Config} */
module.exports = {
  content: [
    "./Components/**/*.razor",
    "./Models/**/*.cs",
    "./Services/**/*.cs",
    "./wwwroot/index.html"
  ],
  theme: {
    extend: {}
  },
  plugins: []
};
