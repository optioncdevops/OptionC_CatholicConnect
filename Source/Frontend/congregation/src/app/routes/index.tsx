import { createBrowserRouter, type RouteObject } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { RouteErrorPage } from '@app/components/layout/RouteErrorPage'
import { PageSpinner } from '@app/components/ui'
import { authenticationRoutes } from '@modules/authentication'
import { dashboardRoutes } from '@modules/dashboard'
import { dioceseRoutes } from '@modules/congregation/dioceses'
import { houseRoutes } from '@modules/congregation/houses'
import { institutionRoutes } from '@modules/congregation/institutions'
import { memberRoutes } from '@modules/congregation/members'
import { parishRoutes } from '@modules/congregation/parishes'
import { profileRoutes } from '@modules/profile'
import { seminaryRoutes } from '@modules/seminaries'
import { userRoutes } from '@modules/users'

/** The router only assembles: each module owns its routes (`modules/{feature}/routes`) and lazy-loads its pages. */
const appRoutes: RouteObject[] = [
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
          ...institutionRoutes,
          ...parishRoutes,
          ...seminaryRoutes,
          ...userRoutes,
          ...profileRoutes,
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
]

/** Every route sits under one parent whose error page is shown when a page or its file cannot be loaded. */
export const router = createBrowserRouter([{ errorElement: <RouteErrorPage />, HydrateFallback: PageSpinner, children: appRoutes }])
