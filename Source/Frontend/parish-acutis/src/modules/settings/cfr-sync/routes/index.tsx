import type { RouteObject } from 'react-router-dom'

/** The CFR Sync screen (menu "CFR Sync", feature 10): one lazy page (rule F-22) with a Diocese and a Parish button inside it. */
export const cfrSyncRoutes: RouteObject[] = [
  { path: 'cfr-sync', lazy: async () => ({ Component: (await import('../pages/CfrSyncPage')).default }) },
]
