import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { PageSpinner } from '@app/components/ui'
import { loginRoute } from '@modules/authentication/routes'
import { showcaseRoutes } from '@modules/components-showcase/routes'
import { dashboardRoutes } from '@modules/dashboard/routes'
import { parishRoutes } from '@modules/parishes/routes'
import { placeholderRoutes } from '@modules/placeholder/routes'

/** The router only assembles: each module owns its routes (`modules/{feature}/routes.tsx`) and lazy-loads its pages. */
export const router = createBrowserRouter([
  { ...loginRoute, HydrateFallback: PageSpinner },
  {
    element: <RequireAuth />,
    HydrateFallback: PageSpinner,
    children: [
      {
        path: '/',
        element: <AppLayout />,
        children: [...dashboardRoutes, ...parishRoutes, ...placeholderRoutes, ...showcaseRoutes, { path: '*', element: <NotFoundPage /> }],
      },
    ],
  },
])
