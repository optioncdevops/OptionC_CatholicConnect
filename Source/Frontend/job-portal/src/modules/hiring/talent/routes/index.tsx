import type { RouteObject } from 'react-router-dom'

/**
 * Talent Search (menu Hiring > Talent Search and Sent Invitations, posters only: the router puts them inside its poster guard; PHASE.md JP7 D7-18): the
 * search (`/talent-search`), one person's profile (`/talent-profile`, the person's id in `location.state`) and the unit's invitations (`/sent-invitations`).
 */
export const talentRoutes: RouteObject[] = [
  { path: 'talent-search', lazy: async () => ({ Component: (await import('../pages/TalentSearchPage')).default }) },
  { path: 'talent-profile', lazy: async () => ({ Component: (await import('../pages/TalentProfilePage')).default }) },
  { path: 'sent-invitations', lazy: async () => ({ Component: (await import('../pages/SentInvitationsPage')).default }) },
]
