import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { PageSpinner } from '@app/components/ui'
import { authenticationRoutes } from '@modules/authentication'
import { dashboardRoutes } from '@modules/dashboard'
import { dioceseRoutes } from '@modules/congregation/dioceses'
import { houseRoutes } from '@modules/congregation/houses'
import { memberRoutes } from '@modules/congregation/members'
import { parishRoutes } from '@modules/congregation/parishes'
import { profileRoutes } from '@modules/profile'
import { seminaryRoutes } from '@modules/seminaries'
import { userRoutes } from '@modules/users'
import { workRoutes } from '@modules/congregation/works'

/** The router only assembles: each module owns its routes (`modules/{feature}/routes`) and lazy-loads its pages. */
export const router = createBrowserRouter([
  ...authenticationRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  {
    element: <RequireAuth />,
    HydrateFallback: PageSpinner,
    children: [
      {
        path: '/',
        element: <AppLayout />,
        children: [
          ...dashboardRoutes,
          ...dioceseRoutes,
          ...houseRoutes,
          ...memberRoutes,
          ...workRoutes,
          ...parishRoutes,
          ...seminaryRoutes,
          ...userRoutes,
          ...profileRoutes,
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
])
