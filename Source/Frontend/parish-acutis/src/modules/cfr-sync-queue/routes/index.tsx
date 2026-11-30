import type { RouteObject } from 'react-router-dom'

/** The CFR Sync Queue screen (menu "CFR Sync Queue", feature 16): one lazy page (rule F-22). */
export const cfrSyncQueueRoutes: RouteObject[] = [
  { path: 'cfr-sync-queue', lazy: async () => ({ Component: (await import('../pages/CfrSyncQueuePage')).default }) },
]
