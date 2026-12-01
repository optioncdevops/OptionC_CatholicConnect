import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { PageSpinner } from '@app/components/ui'
import { academicsRoutes } from '@modules/academics'
import { admissionsRoutes } from '@modules/admissions'
import { auditLogRoutes } from '@modules/audit-log'
import { dashboardRoutes } from '@modules/dashboard'
import { evaluationsRoutes } from '@modules/evaluations'
import { formationRoutes } from '@modules/formation'
import { internshipsRoutes } from '@modules/internships'
import { milestonesRoutes } from '@modules/milestones'
import { myPortalRoutes } from '@modules/my-portal'
import { myProfileRoutes } from '@modules/my-profile'
import { notificationsRoutes } from '@modules/notifications'
import { MenuGuard, PortalHeaderActions, portalShellRoutes } from '@modules/portal-shell'
import { prototypeGuideRoutes } from '@modules/prototype-guide'
import { reportsRoutes } from '@modules/reports'
import { seminariansRoutes } from '@modules/seminarians'
import { seminaryProfileRoutes } from '@modules/seminary-profile'
import { settingsRoutes } from '@modules/settings'
import { staffRightsRoutes } from '@modules/staff-rights'
import { chooseSeminaryRoute, signInRoute } from '@modules/sign-in'

/**
 * The router only assembles: each module owns its routes and lazy-loads its pages. Every portal page sits behind `MenuGuard`, which opens only the pages
 * of the signed-in person's menu (Access Denied otherwise); an unknown address is Not Found.
 */
export const router = createBrowserRouter([
  { ...signInRoute, HydrateFallback: PageSpinner },
  {
    element: <RequireAuth />,
    HydrateFallback: PageSpinner,
    children: [
      { ...chooseSeminaryRoute, HydrateFallback: PageSpinner },
      {
        path: '/',
        element: <AppLayout headerActions={<PortalHeaderActions />} />,
        children: [
          {
            element: <MenuGuard />,
            children: [
              ...dashboardRoutes, ...admissionsRoutes, ...seminariansRoutes, ...formationRoutes, ...evaluationsRoutes, ...academicsRoutes, ...internshipsRoutes,
              ...milestonesRoutes, ...reportsRoutes, ...seminaryProfileRoutes, ...staffRightsRoutes, ...settingsRoutes, ...auditLogRoutes, ...myPortalRoutes, ...myProfileRoutes,
              ...notificationsRoutes, ...prototypeGuideRoutes, ...portalShellRoutes,
            ],
          },
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
])
