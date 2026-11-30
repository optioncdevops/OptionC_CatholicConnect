import type { RouteObject } from 'react-router-dom'

/**
 * The Checklist screen (feature 11, menu path `/checklist`): the tasks of one event (`/checklist?eventId=12`, or the event picker). Add, edit and view
 * are a side drawer of the page, so the module has the one route.
 */
export const checklistRoutes: RouteObject[] = [
  { path: 'checklist', lazy: async () => ({ Component: (await import('../pages/ChecklistListPage')).default }) },
]
