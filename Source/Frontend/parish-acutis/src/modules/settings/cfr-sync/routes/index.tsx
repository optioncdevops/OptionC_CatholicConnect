import type { RouteObject } from 'react-router-dom'

/** The two CFR Sync screens (menu "CFR Sync - Diocese", feature 10, and "CFR Sync - Parish", feature 11): one lazy page each (rule F-22). */
export const cfrSyncRoutes: RouteObject[] = [
  { path: 'cfr-sync-diocese', lazy: async () => ({ Component: (await import('../pages/CfrSyncDiocesePage')).default }) },
  { path: 'cfr-sync-parish', lazy: async () => ({ Component: (await import('../pages/CfrSyncParishPage')).default }) },
]
