import type { RouteObject } from 'react-router-dom'

/** The Communication Center (UI only, every signed-in user: member, staff, admin): `/communication-center`. */
export const communicationCenterRoutes: RouteObject[] = [
  { path: 'communication-center', lazy: async () => ({ Component: (await import('../pages/CommunicationCenterPage')).default }) },
]
