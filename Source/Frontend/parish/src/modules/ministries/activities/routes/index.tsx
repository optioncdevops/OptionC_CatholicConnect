import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/ActivityFormPage')).default })

/**
 * The Activities screens: the calendar and the church activities (`/activities`, feature 98), the activities of one council, association, community, base
 * community or program (`/parent-activities`, the parent in `location.state`, the parent page's right), and the form (`/add-activity`, `/edit-activity`).
 */
export const activityRoutes: RouteObject[] = [
  { path: 'activities', lazy: async () => ({ Component: (await import('../pages/ActivitiesPage')).default }) },
  { path: 'parent-activities', lazy: async () => ({ Component: (await import('../pages/ParentActivitiesPage')).default }) },
  { path: 'add-activity', lazy: formPage },
  { path: 'edit-activity', lazy: formPage },
]
