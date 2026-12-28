export default defineNuxtConfig({
  compatibilityDate: '2026-12-01',
  devtools: { enabled: false },
  telemetry: false,
  css: ['bootstrap/dist/css/bootstrap.min.css', '@fontsource-variable/inter', '~/assets/site.css', '~/assets/admin.css'],
  app: {
    head: {
      charset: 'utf-8',
      viewport: 'width=device-width, initial-scale=1.0',
      link: [
        { rel: 'icon', type: 'image/png', href: '/img/logo-full.png' },
        { key: 'touch-icon', rel: 'apple-touch-icon', href: '/img/logo-full.png' },
      ],
      script: [{ src: '/js/theme-init.js' }],
    },
  },
  runtimeConfig: {
    apiBase: 'http://localhost:5017',
    public: {
      siteUrl: 'https://tomaszkraft.pl',
    },
  },
  routeRules: {
    '/**': {
      headers: {
        'X-Content-Type-Options': 'nosniff',
        'X-Frame-Options': 'DENY',
        'Referrer-Policy': 'no-referrer',
        'Permissions-Policy': 'camera=(), microphone=(), geolocation=()',
        'Cross-Origin-Opener-Policy': 'same-origin',
      },
    },
    '/admin': { ssr: false, headers: { 'X-Robots-Tag': 'noindex' } },
    '/admin/**': { ssr: false, headers: { 'X-Robots-Tag': 'noindex' } },
  },
});
