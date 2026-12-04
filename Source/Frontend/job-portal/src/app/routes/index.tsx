import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { PageSpinner } from '@app/components/ui'
import { dashboardRoutes } from '@modules/dashboard'
import { placeholderRoutes } from '@modules/placeholder/routes'
import { accountRoutes, SessionRefresh, signInRoutes, SwitchAccountButton } from '@modules/sign-in'

/**
 * The router only assembles: each module owns its routes (`modules/{feature}/routes`) and lazy-loads its pages. The signed-in part reads the session again
 * once (`SessionRefresh`) and the top bar has the Switch Account button of a person with several accounts.
 */
export const router = createBrowserRouter([
  ...signInRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  {
    element: <RequireAuth />,
    HydrateFallback: PageSpinner,
    children: [
      {
        element: <SessionRefresh />,
        children: [
          {
            path: '/',
            element: <AppLayout headerActions={<SwitchAccountButton />} />,
            children: [
              ...dashboardRoutes,
              ...accountRoutes,
              ...placeholderRoutes,
              { path: '*', element: <NotFoundPage /> },
            ],
          },
        ],
      },
    ],
  },
])
