import type { RouteObject } from 'react-router-dom'

/** Milestones: the petitions and one petition (the id in `location.state`). */
export const milestonesRoutes: RouteObject[] = [
  { path: 'milestones', lazy: async () => ({ Component: (await import('../pages/MilestonesListPage')).default }) },
  { path: 'petition-details', lazy: async () => ({ Component: (await import('../pages/PetitionDetailsPage')).default }) },
]
