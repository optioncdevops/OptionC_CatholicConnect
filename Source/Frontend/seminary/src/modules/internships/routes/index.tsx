import type { RouteObject } from 'react-router-dom'

/** Internships: the list, New Placement, Edit Placement and one placement (the id in `location.state`). */
export const internshipsRoutes: RouteObject[] = [
  { path: 'internships', lazy: async () => ({ Component: (await import('../pages/InternshipsListPage')).default }) },
  { path: 'add-placement', lazy: async () => ({ Component: (await import('../pages/PlacementFormPage')).default }) },
  { path: 'edit-placement', lazy: async () => ({ Component: (await import('../pages/PlacementFormPage')).default }) },
  { path: 'placement-details', lazy: async () => ({ Component: (await import('../pages/PlacementDetailsPage')).default }) },
]
