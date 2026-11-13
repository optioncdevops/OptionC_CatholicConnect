import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/LiturgyReadingFormPage')).default })

/** The liturgy screens (menu "Liturgy Calendar", feature 9): the calendar and grid list, the add and edit form (the reading id in `location.state`) and the Excel import. */
export const liturgyCalendarRoutes: RouteObject[] = [
  { path: 'liturgy-calendar', lazy: async () => ({ Component: (await import('../pages/LiturgyReadingListPage')).default }) },
  { path: 'add-liturgy-calendar', lazy: form },
  { path: 'edit-liturgy-calendar', lazy: form },
  { path: 'import-reading', lazy: async () => ({ Component: (await import('../pages/LiturgyReadingImportPage')).default }) },
]
