export default defineNuxtConfig({
  compatibilityDate: '2025-07-15',
  devServer: { host: '127.0.0.1', port: 21377 },
  devtools: { enabled: false },
  runtimeConfig: { public: { apiBase: 'http://127.0.0.1:21378' } },
  modules: ['@nuxt/ui'],
  css: ['~/assets/css/main.css'],
  ui: { fonts: false, colorMode: false }
})
