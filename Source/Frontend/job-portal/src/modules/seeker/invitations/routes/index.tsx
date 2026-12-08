import type { RouteObject } from 'react-router-dom'

/** My Invitations (menu Seeker > My Invitations, Job Seekers only: the router puts it inside its seeker guard; PHASE.md JP7 T5): `/invitations`. */
export const invitationRoutes: RouteObject[] = [
  { path: 'invitations', lazy: async () => ({ Component: (await import('../pages/InvitationListPage')).default }) },
]
