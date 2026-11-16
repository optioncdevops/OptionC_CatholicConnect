import { createBrowserRouter } from 'react-router-dom'
import { PortalLayout } from '@app/components/layout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { PageSpinner } from '@app/components/ui'
import { bookingRoutes } from '@modules/bookings'
import { NotificationBell, notificationRoutes } from '@modules/notifications'
import { participantAccountProtectedRoutes, participantAccountRoutes } from '@modules/participant-account'
import { participantLiveStreamRoutes } from '@modules/participant-live-streams'
import { participantSurveyRoutes } from '@modules/participant-surveys'
import { publicEventRoutes } from '@modules/public-events'

/** The links of the portal header; My Events needs a signed-in participant. */
const PORTAL_NAV = [
  { label: 'Find Events', to: '/' },
  { label: 'My Events', to: '/my-events', requiresAuth: true },
] as const

/** The router only assembles: each module owns its routes (`modules/{feature}/routes/index.tsx`) and lazy-loads its pages. */
export const router = createBrowserRouter([
  {
    path: '/',
    element: <PortalLayout nav={PORTAL_NAV} signedInActions={<NotificationBell />} changePasswordPath="/change-password" />,
    HydrateFallback: PageSpinner,
    children: [
      ...publicEventRoutes,
      ...participantAccountRoutes,
      {
        element: <RequireAuth />,
        children: [...participantAccountProtectedRoutes, ...bookingRoutes, ...participantLiveStreamRoutes, ...participantSurveyRoutes, ...notificationRoutes],
      },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
])
