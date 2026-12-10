/// <reference types="vitest/config" />
import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv } from 'vite'

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '')
  return {
    plugins: [react()],
    build: {
      // Monaco Editor (~4 MB) alohida chunk: faqat kod muharriri ochilganda yuklanadi, asosiy JS ~380 KB.
      chunkSizeWarningLimit: 4500,
    },
    test: {
      environment: 'jsdom',
      setupFiles: ['./src/test/setup.ts'],
      css: false,
      restoreMocks: true,
    },
    server: {
      port: 5173,
      proxy: {
        // /api so'rovlarini lokal backendga yo'naltiradi (CORS muammosiz)
        '/api': {
          target: env.VITE_API_PROXY_TARGET || 'http://localhost:5062',
          changeOrigin: true,
        },
      },
    },
  }
})
