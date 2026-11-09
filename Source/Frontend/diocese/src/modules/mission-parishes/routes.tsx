import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('./pages/MissionParishFormPage')).default })

/** The mission parish screens (legacy `/sub-parish-details`, `/add-sub-parish`, `/sub-parish/:id`; menu "Mission Parish", feature 11). */
export const missionParishRoutes: RouteObject[] = [
  { path: 'mission-parishes', lazy: async () => ({ Component: (await import('./pages/MissionParishListPage')).default }) },
  { path: 'mission-parishes/new', lazy: form },
  { path: 'mission-parishes/:id/edit', lazy: form },
]
