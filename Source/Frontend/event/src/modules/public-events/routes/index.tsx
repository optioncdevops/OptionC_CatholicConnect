import type { RouteObject } from 'react-router-dom'

const findEventsPage = async () => ({ Component: (await import('../pages/FindEventsPage')).default })
const landingPage = async () => ({ Component: (await import('../pages/EventLandingPage')).default })

/**
 * The public landing page of an event, open to anyone and outside the sign-in guard: `/registration?e=<encrypted token>` and, for a shared link,
 * `/sharing?e=<encrypted token>` (the same page; the address carries an encrypted token of the event made by the API, never the event id).
 */
export const publicEventRoutes: RouteObject[] = [
  { path: '/find-events', lazy: findEventsPage },
  { path: '/registration', lazy: landingPage },
  { path: '/sharing', lazy: landingPage },
]
