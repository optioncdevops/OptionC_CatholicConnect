import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { PageSpinner } from '@app/components/ui'
import { academicsRoutes } from '@modules/academics'
import { admissionsRoutes, documentViewRoute } from '@modules/admissions'
import { evaluationsRoutes } from '@modules/evaluations'
import { formationRoutes } from '@modules/formation'
import { internshipsRoutes } from '@modules/internships'
import { milestonesRoutes } from '@modules/milestones'
import { MenuGuard, PortalHeaderActions, portalShellRoutes } from '@modules/portal-shell'
import { userDetailsRoutes } from '@modules/user-details'
import { seminaryProfileRoutes } from '@modules/seminary-profile'
import { settingsRoutes } from '@modules/settings'
import { staffRightsRoutes } from '@modules/staff-rights'
import { dashboardRoutes } from '@modules/dashboard'
import { chooseSeminaryRoute, signInRoute } from '@modules/sign-in'

/**
 * The router only assembles: each module owns its routes and lazy-loads its pages. Every portal page sits behind `MenuGuard`, which opens only the pages
 * of the signed-in person's menu (Access Denied otherwise); a menu whose API is not built yet shows Not Available Yet; an unknown address is Not Found.
 */
export const router = createBrowserRouter([
  { ...signInRoute, HydrateFallback: PageSpinner },
  {
    element: <RequireAuth />,
    HydrateFallback: PageSpinner,
    children: [
      { ...chooseSeminaryRoute, HydrateFallback: PageSpinner },
      { ...documentViewRoute, HydrateFallback: PageSpinner },
      {
        path: '/',
        element: <AppLayout headerActions={<PortalHeaderActions />} />,
        children: [
          {
            element: <MenuGuard />,
            children: [
              ...dashboardRoutes, ...admissionsRoutes, ...userDetailsRoutes, ...formationRoutes, ...evaluationsRoutes, ...academicsRoutes, ...internshipsRoutes,
              ...milestonesRoutes, ...seminaryProfileRoutes, ...staffRightsRoutes, ...settingsRoutes,
              ...portalShellRoutes,
            ],
          },
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
])
