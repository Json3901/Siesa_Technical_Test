/// <reference types="vitest/config" />
import { defineConfig, loadEnv } from 'vite'
import react from '@vitejs/plugin-react'

// The API URL comes from src/frontend/.env (copy .env.example). Proxying /api avoids CORS in development.
// API_URL has no VITE_ prefix, so it is never bundled into the browser code.
export default defineConfig(({ command, mode }) => {
  const apiTarget = loadEnv(mode, process.cwd(), '').API_URL
  // Only the dev server needs it: `vite build` and Vitest (mode "test") run without it, as in CI.
  if (!apiTarget && command === 'serve' && mode !== 'test') {
    throw new Error('API_URL is not set: copy src/frontend/.env.example to src/frontend/.env.')
  }

  return {
    plugins: [react()],
    server: {
      port: 5173,
      proxy: apiTarget ? { '/api': { target: apiTarget, changeOrigin: true } } : undefined,
    },
    css: {
      preprocessorOptions: {
        scss: { quietDeps: true, silenceDeprecations: ['import', 'global-builtin', 'color-functions', 'if-function'] },
      },
    },
    test: {
      environment: 'jsdom',
      globals: true,
      setupFiles: ['./src/test/setup.ts'],
      css: false,
      coverage: {
        provider: 'v8',
        reporter: ['text', 'html'],
        include: ['src/**/*.{ts,tsx}'],
        exclude: ['src/main.tsx', 'src/test/**', 'src/**/*.test.{ts,tsx}', 'src/**/*.d.ts'],
        thresholds: { lines: 80, functions: 80, branches: 80, statements: 80 },
      },
    },
  }
})
