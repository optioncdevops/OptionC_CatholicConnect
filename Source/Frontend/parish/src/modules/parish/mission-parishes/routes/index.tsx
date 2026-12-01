import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/MissionParishFormPage')).default })

/** The Mission Parishes screens (feature 34): the list (`/mission-parishes`), the add (`/add-mission-parish`) and the edit (`/edit-mission-parish`, the id in `location.state`). */
export const missionParishRoutes: RouteObject[] = [
  { path: 'mission-parishes', lazy: async () => ({ Component: (await import('../pages/MissionParishListPage')).default }) },
  { path: 'add-mission-parish', lazy: formPage },
  { path: 'edit-mission-parish', lazy: formPage },
]
