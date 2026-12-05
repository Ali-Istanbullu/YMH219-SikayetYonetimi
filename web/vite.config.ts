/// <reference types="vitest/config" />
import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// Gelistirmede /api ve /hub istekleri Vite uzerinden API'ye gecer: tarayici tek adres gorur, yenileme cerezi ve CORS
// sorunsuz. API gelistirme sertifikasi kendinden imzali oldugu icin secure: false (sadece bu yerel proxy'de).
const apiAdresi = process.env.API_ADRESI ?? 'https://localhost:7180'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      '/api': { target: apiAdresi, changeOrigin: true, secure: false },
    },
  },
  build: {
    // Ana parca (React + MUI + oturum) ~545 kB, gzip ~176 kB (05.12 olcum); sayfalar ayri parcalarda (lazy).
    chunkSizeWarningLimit: 600,
  },
  test: {
    environment: 'jsdom',
    setupFiles: ['./src/test/kurulum.ts'],
    include: ['src/**/*.test.{ts,tsx}'],
    css: false,
  },
})
