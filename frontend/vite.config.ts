import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv } from 'vite'

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '')
  return {
    plugins: [react()],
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
