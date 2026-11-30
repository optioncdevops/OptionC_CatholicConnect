import type { RouteObject } from 'react-router-dom'

/** Formation: the grid of seminarians by stage, stage proposals and approvals. */
export const formationRoutes: RouteObject[] = [
  { path: 'formation', lazy: async () => ({ Component: (await import('../pages/FormationPage')).default }) },
]
