import type { RouteObject } from 'react-router-dom'

/** The full Daily Readings page, opened by Read More on the Bible Readings tab of the Prayer page. */
export const readingRoutes: RouteObject[] = [
  { path: 'bible-readings', lazy: async () => ({ Component: (await import('../pages/DailyReadingsPage')).default }) },
]
