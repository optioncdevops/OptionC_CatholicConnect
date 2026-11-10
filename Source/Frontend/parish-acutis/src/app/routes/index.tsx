import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { PageSpinner } from '@app/components/ui'
import { forgotPasswordRoute, loginRoute } from '@modules/authentication/routes'
import { showcaseRoutes } from '@modules/components-showcase/routes'
import { dashboardRoutes } from '@modules/dashboard/routes'
import { dataAcquisitionRoutes } from '@modules/data-acquisition'
import { dioceseRoutes } from '@modules/dioceses'
import { parishRoutes } from '@modules/parishes'
import { placeholderRoutes } from '@modules/placeholder/routes'
import { profileRoutes } from '@modules/profile'
import { userRightRoutes } from '@modules/user-rights'
import { userRoutes } from '@modules/users'

/** The router only assembles: each module owns its routes (`modules/{feature}/routes/index.tsx`, exported by the feature barrel) and lazy-loads its pages. */
export const router = createBrowserRouter([
  { ...loginRoute, HydrateFallback: PageSpinner },
  { ...forgotPasswordRoute, HydrateFallback: PageSpinner },
  {
    element: <RequireAuth />,
    HydrateFallback: PageSpinner,
    children: [
      {
        path: '/',
        element: <AppLayout />,
        children: [...dashboardRoutes, ...dataAcquisitionRoutes, ...dioceseRoutes, ...parishRoutes, ...userRightRoutes, ...userRoutes, ...profileRoutes, ...placeholderRoutes, ...showcaseRoutes, { path: '*', element: <NotFoundPage /> }],
      },
    ],
  },
])
