import path from 'node:path'
import { defineConfig } from 'vitest/config'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'

export default defineConfig({
  plugins: [react(), tailwindcss()],

  server: { port: 5181, strictPort: true, open: true },

  build: {
    target: 'es2022',
    sourcemap: false,
    chunkSizeWarningLimit: 700,
    rollupOptions: {
      output: {
        // Hashed vendor chunks: a release that changes only app code leaves these files (and the browser cache) untouched.
        manualChunks(id) {
          if (id.includes('node_modules/react-dom') || id.includes('node_modules/react/')) return 'react-vendor'
          if (id.includes('node_modules/react-router')) return 'router'
          if (id.includes('node_modules/recharts') || id.includes('node_modules/d3-')) return 'charts'
          if (id.includes('node_modules/@tanstack')) return 'tanstack'
          return undefined
        },
      },
    },
  },

  resolve: {
    alias: {
      '@app': path.resolve(import.meta.dirname, 'src/app'),
      '@designSystem': path.resolve(import.meta.dirname, 'src/designSystem'),
      '@modules': path.resolve(import.meta.dirname, 'src/modules'),
      '@mocks': path.resolve(import.meta.dirname, 'src/mocks'),
      '@assets': path.resolve(import.meta.dirname, 'src/assets'),
    },
  },

  test: {
    environment: 'jsdom',
    globals: true,
    setupFiles: ['./src/test/setup.ts'],
    css: false,
  },
})
