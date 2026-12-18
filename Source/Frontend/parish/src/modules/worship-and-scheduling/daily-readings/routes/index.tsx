import type { RouteObject } from 'react-router-dom'

/** The Daily Reading page (`/daily-readings`, menu feature 63): today's Mass readings from Catholic Content. */
export const dailyReadingRoutes: RouteObject[] = [
  { path: 'daily-readings', lazy: async () => ({ Component: (await import('../pages/DailyReadingPage')).default }) },
]
