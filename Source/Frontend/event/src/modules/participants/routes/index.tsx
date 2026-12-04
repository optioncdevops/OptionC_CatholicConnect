import type { RouteObject } from 'react-router-dom'

/** The Participants screen (feature 47, menu path `/participants`): one read-only list of the participant accounts that booked an event of the organization. */
export const participantRoutes: RouteObject[] = [
  { path: 'participants', lazy: async () => ({ Component: (await import('../pages/ParticipantListPage')).default }) },
]
