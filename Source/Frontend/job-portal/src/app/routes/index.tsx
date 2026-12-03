import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { PageSpinner } from '@app/components/ui'
import { forgotPasswordRoute, loginRoute } from '@modules/authentication/routes'
import { dashboardRoutes } from '@modules/dashboard'
import { placeholderRoutes } from '@modules/placeholder/routes'

/** The router only assembles: each module owns its routes (`modules/{feature}/routes`) and lazy-loads its pages. */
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
        children: [
          ...dashboardRoutes,
          ...placeholderRoutes,
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
])
