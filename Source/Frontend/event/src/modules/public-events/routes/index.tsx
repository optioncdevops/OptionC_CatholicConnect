import type { RouteObject } from 'react-router-dom'

const landingPage = async () => ({ Component: (await import('../pages/EventLandingPage')).default })

/**
 * The public landing page of an event, open to anyone and outside the sign-in guard: `/registration?eventId=12` and, for a shared link,
 * `/sharing?eventId=12` (the same page; the id on the query string is the legacy-compatible public link, the one exception to rule F-22).
 */
export const publicEventRoutes: RouteObject[] = [
  { path: '/registration', lazy: landingPage },
  { path: '/sharing', lazy: landingPage },
]
