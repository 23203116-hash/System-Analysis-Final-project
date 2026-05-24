module.exports = {
  content: ['./index.html', './src/**/*.{js,jsx,ts,tsx}'],
  theme: {
    extend: {
      fontFamily: {
        sans: [
          'ui-sans-serif',
          'system-ui',
          '-apple-system',
          'BlinkMacSystemFont',
          'Segoe UI',
          'Roboto',
          'Helvetica Neue',
          'Arial',
          'Noto Sans',
          'Apple Color Emoji',
          'Segoe UI Emoji'
        ]
      },
      boxShadow: {
        soft: '0 8px 24px rgba(0,0,0,0.08)',
        inner: 'inset 0 1px 0 rgba(255,255,255,0.6)'
      }
    }
  },
  plugins: [require('@tailwindcss/forms')]
}
