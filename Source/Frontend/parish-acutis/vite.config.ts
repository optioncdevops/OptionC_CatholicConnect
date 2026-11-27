import path from 'node:path'
import { defineConfig } from 'vite'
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
      // devexpress-reporting-react imports its widgets from the devextreme-react barrel, which does not declare itself free of side effects,
      // so every DevExtreme widget would ship with the report viewer. The wrappers only define components: marking the top-level wrappers
      // (not esm/core) side-effect free lets the unused ones drop out.
      treeshake: { moduleSideEffects: (id: string) => (/node_modules[\\/]devextreme-react[\\/]esm[\\/][\w-]+\.js$/.test(id) ? false : undefined) },
      output: {
        // Hashed vendor chunks: a release that changes only app code leaves these files (and the browser cache) untouched. Priority decides which group takes
        // a module that two of them match. The charts chunk holds recharts and ONLY the libraries it alone uses, so no page
        // without a chart (sign-in, lists, forms) downloads it: a helper shared with React (react-is, use-sync-external-store, scheduler, the JSX runtime) stays in
        // react-vendor, which every page loads anyway.
        codeSplitting: {
          groups: [
            { name: 'react-vendor', test: /node_modules[/](react-dom|react|scheduler|react-is|use-sync-external-store)[/]/, priority: 60 },
            { name: 'ui-vendor', test: /node_modules[/](clsx|tailwind-merge|tiny-invariant)[/]/, priority: 55 },
            { name: 'router', test: /node_modules[/]react-router/, priority: 50 },
            { name: 'charts', test: /node_modules[/](recharts[/]|d3-|victory-vendor|internmap|decimal[.]js-light|eventemitter3|lodash|es-toolkit|immer|reselect|redux|@reduxjs)/, priority: 40, includeDependenciesRecursively: false },
            { name: 'tanstack', test: /node_modules[/]@tanstack/, priority: 30 },
            { name: 'zod', test: /node_modules[/]zod[/]/, priority: 30 },
            { name: 'axios', test: /node_modules[/]axios[/]/, priority: 30 },
            { name: 'sonner', test: /node_modules[/]sonner[/]/, priority: 30 },
            { name: 'react-hook-form', test: /node_modules[/](react-hook-form|@hookform)[/]/, priority: 30 },
            { name: 'date-fns', test: /node_modules[/]date-fns[/]/, priority: 30 },
            // DevExpress Reporting (only the lazy report viewer loads it), in pieces below the chunk-size limit.
            { name: 'devexpress', test: /node_modules[\\/](devextreme|devextreme-react|devexpress-reporting|devexpress-reporting-react|@devexpress|knockout|jquery|ace-builds)[\\/]/, priority: 20, maxSize: 500_000 },
          ],
        },
      },
    },
  },

  resolve: {
    alias: {
      '@app': path.resolve(import.meta.dirname, 'src/app'),
      '@designSystem': path.resolve(import.meta.dirname, 'src/designSystem'),
      '@modules': path.resolve(import.meta.dirname, 'src/modules'),
      '@assets': path.resolve(import.meta.dirname, 'src/assets'),
    },
  },
})
