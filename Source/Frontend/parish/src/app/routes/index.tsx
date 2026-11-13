import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { PageSpinner } from '@app/components/ui'
import { forgotPasswordRoute, loginRoute } from '@modules/authentication/routes'
import { autoLoginRoutes } from '@modules/auto-login'
import { churchProfileRoutes } from '@modules/church-profile'
import { showcaseRoutes } from '@modules/components-showcase/routes'
import { dashboardRoutes } from '@modules/dashboard/routes'
import { dataAcquisitionRoutes } from '@modules/data-acquisition'
import { generalSettingRoutes } from '@modules/general-settings'
import { missionParishRoutes } from '@modules/mission-parishes'
import { ourPastorsRoutes } from '@modules/our-pastors'
import { parishProfileRoutes } from '@modules/parish-profile'
import { placeholderRoutes } from '@modules/placeholder/routes'
import { profileRoutes } from '@modules/profile'
import { userRightRoutes } from '@modules/user-rights'

/** The router only assembles: each module owns its routes (`modules/{feature}/routes`) and lazy-loads its pages. */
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
        children: [
          ...dashboardRoutes,
          ...userRightRoutes,
          ...dataAcquisitionRoutes,
          ...generalSettingRoutes,
          ...profileRoutes,
          ...churchProfileRoutes,
          ...parishProfileRoutes,
          ...missionParishRoutes,
          ...ourPastorsRoutes,
          ...placeholderRoutes,
          ...showcaseRoutes,
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
])
