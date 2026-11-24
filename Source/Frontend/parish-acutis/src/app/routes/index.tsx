import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { PageSpinner } from '@app/components/ui'
import { loginRoute } from '@modules/authentication/routes'
import { cfrSyncRoutes } from '@modules/cfr-sync'
import { congregationRequestRoutes } from '@modules/congregation-requests'
import { congregationRoutes } from '@modules/congregations'
import { dashboardRoutes } from '@modules/dashboard/routes'
import { dataAcquisitionRoutes } from '@modules/data-acquisition'
import { dioceseRoutes } from '@modules/dioceses'
import { liturgyCalendarRoutes } from '@modules/liturgy-calendar'
import { parishRoutes } from '@modules/parishes'
import { passwordResetRoutes } from '@modules/password-reset'
import { profileRoutes } from '@modules/profile'
import { userRightRoutes } from '@modules/user-rights'
import { userRoutes } from '@modules/users'

/** The router only assembles: each module owns its routes (`modules/{feature}/routes/index.tsx`, exported by the feature barrel) and lazy-loads its pages. */
export const router = createBrowserRouter([
  { ...loginRoute, HydrateFallback: PageSpinner },
  ...passwordResetRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  {
    element: <RequireAuth />,
    HydrateFallback: PageSpinner,
    children: [
      {
        path: '/',
        element: <AppLayout />,
        children: [...dashboardRoutes, ...cfrSyncRoutes, ...congregationRoutes, ...congregationRequestRoutes, ...dataAcquisitionRoutes, ...dioceseRoutes, ...liturgyCalendarRoutes, ...parishRoutes, ...userRightRoutes, ...userRoutes, ...profileRoutes, { path: '*', element: <NotFoundPage /> }],
      },
    ],
  },
])
