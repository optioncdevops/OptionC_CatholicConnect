import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/DailyReadingFormPage')).default })

/** The Daily Reading screens (menu feature 63): the list (`/daily-readings`) and the form (`/add-daily-reading`, `/edit-daily-reading`). */
export const dailyReadingRoutes: RouteObject[] = [
  { path: 'daily-readings', lazy: async () => ({ Component: (await import('../pages/DailyReadingListPage')).default }) },
  { path: 'add-daily-reading', lazy: formPage },
  { path: 'edit-daily-reading', lazy: formPage },
]