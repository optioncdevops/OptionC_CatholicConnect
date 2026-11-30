import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/MissionParishFormPage')).default })

/** The mission parish screens (legacy `/sub-parish-details`, `/add-sub-parish`, `/sub-parish/:id`; menu "Mission Parish", feature 11): the list, and the add and edit form (the id in `location.state`). */
export const missionParishRoutes: RouteObject[] = [
  { path: 'mission-parishes', lazy: async () => ({ Component: (await import('../pages/MissionParishListPage')).default }) },
  { path: 'add-mission-parish', lazy: form },
  { path: 'edit-mission-parish', lazy: form },
]
