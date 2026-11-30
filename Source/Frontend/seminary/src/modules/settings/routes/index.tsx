import type { RouteObject } from 'react-router-dom'

/** Administration > Settings (one tab per list or rule). */
export const settingsRoutes: RouteObject[] = [
  { path: 'settings', lazy: async () => ({ Component: (await import('../pages/SettingsPage')).default }) },
]
