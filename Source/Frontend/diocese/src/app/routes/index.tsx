import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { PageSpinner } from '@app/components/ui'
import { forgotPasswordRoute, loginRoute } from '@modules/authentication/routes'
import { autoLoginRoutes } from '@modules/auto-login'
import { showcaseRoutes } from '@modules/components-showcase/routes'
import { dashboardRoutes } from '@modules/dashboard/routes'
import { dioceseRoutes } from '@modules/diocese/routes'
import { missionParishRoutes } from '@modules/mission-parishes/routes'
import { parishRoutes } from '@modules/parishes/routes'
import { placeholderRoutes } from '@modules/placeholder/routes'
import { religiousPeopleRoutes } from '@modules/religious-people'
import { vicariateRoutes } from '@modules/vicariates/routes'

/** The router only assembles: each module owns its routes (`modules/{feature}/routes.tsx`) and lazy-loads its pages. */
export const router = createBrowserRouter([
  { ...loginRoute, HydrateFallback: PageSpinner },
  { ...forgotPasswordRoute, HydrateFallback: PageSpinner },
  ...autoLoginRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  {
    element: <RequireAuth />,
    HydrateFallback: PageSpinner,
    children: [
      {
        path: '/',
        element: <AppLayout />,
        children: [...dashboardRoutes, ...dioceseRoutes, ...vicariateRoutes, ...parishRoutes, ...missionParishRoutes, ...religiousPeopleRoutes, ...placeholderRoutes, ...showcaseRoutes, { path: '*', element: <NotFoundPage /> }],
      },
    ],
  },
])
