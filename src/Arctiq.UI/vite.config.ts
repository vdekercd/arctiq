import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// Aspire injects the API base URL as an environment variable:
// services__arctiq-api__https__0  (HTTPS, preferred)
// services__arctiq-api__http__0   (HTTP, fallback)
const apiBase =
  process.env['services__arctiq-api__https__0'] ??
  process.env['services__arctiq-api__http__0'] ??
  'http://localhost:5000'

export default defineConfig({
  plugins: [react()],
  server: {
    port: parseInt(process.env['VITE_PORT'] ?? '3000'),
    proxy: {
      '/api': {
        target: apiBase,
        changeOrigin: true,
        secure: false,
      },
    },
  },
})
