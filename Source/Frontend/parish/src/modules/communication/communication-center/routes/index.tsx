import type { RouteObject } from 'react-router-dom'

/**
 * The Communication Center (every signed-in user: member, staff, admin): `/communication-center/:tab`, one address per tab (`messages`, `notifications`,
 * `sms-email-notifications`, `pastor-bulletin`, `prayer-requests`, `newsletters`), so a reload keeps the tab; `/communication-center` alone is Messages.
 */
export const communicationCenterRoutes: RouteObject[] = [
  { path: 'communication-center/:tab?', lazy: async () => ({ Component: (await import('../pages/CommunicationCenterPage')).default }) },
]
