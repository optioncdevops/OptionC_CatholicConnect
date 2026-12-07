import { createBrowserRouter, type RouteObject } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { PageSpinner } from '@app/components/ui'
import { loginRoute } from '@modules/authentication/routes'
import { RequireRead } from './RequireRead'
import { cfrSyncRoutes } from '@modules/settings/cfr-sync'
import { CONGREGATION_REQUEST_PATHS, congregationRequestRoutes } from '@modules/administration/congregation-requests'
import { CONGREGATION_PATHS, congregationRoutes } from '@modules/administration/congregations'
import { dashboardRoutes } from '@modules/dashboard/routes'
import { dataAcquisitionRoutes } from '@modules/settings/data-acquisition'
import { DIOCESE_PATHS, dioceseRoutes } from '@modules/administration/dioceses'
import { INSTITUTION_PATHS, institutionRoutes } from '@modules/administration/institutions'
import { LITURGY_PATHS, liturgyCalendarRoutes } from '@modules/settings/liturgy-calendar'
import { ORGANIZATION_PATHS, organizationAccessRightRoutes, organizationRoutes } from '@modules/administration/organizations'
import { PARISH_PATHS, parishRoutes } from '@modules/administration/parishes'
import { SEMINARY_PATHS, seminaryRoutes } from '@modules/administration/seminaries'
import { passwordResetRoutes } from '@modules/password-reset'
import { profileRoutes } from '@modules/profile'
import { ROLE_PATHS, roleRoutes } from '@modules/administration/roles'
import { USER_RIGHTS_PATH, userRightRoutes } from '@modules/settings/user-rights'
import { USER_PATHS, userRoutes } from '@modules/administration/users'

/** Wraps a feature's routes in the read guard of its menu page (a role without a right to the page is sent to the dashboard). */
const guarded = (routePath: string, routes: RouteObject[]): RouteObject => ({ element: <RequireRead routePath={routePath} />, children: routes })

/** The router only assembles: each module owns its routes (`modules/{feature}/routes/index.tsx`, exported by the feature barrel) and lazy-loads its pages. */
export const router = createBrowserRouter([
  { ...loginRoute, HydrateFallback: PageSpinner },
  ...passwordResetRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  {
    element: <RequireAuth />,
    HydrateFallback: PageSpinner,
    children: [
      {
        path: '/',
        element: <AppLayout />,
        children: [
          ...dashboardRoutes,
          ...cfrSyncRoutes.map((route) => guarded(`/${route.path ?? ''}`, [route])),
          guarded(CONGREGATION_PATHS.list, congregationRoutes),
          guarded(CONGREGATION_REQUEST_PATHS.list, congregationRequestRoutes),
          guarded('/data-acquisition', dataAcquisitionRoutes),
          guarded(DIOCESE_PATHS.list, dioceseRoutes),
          guarded(INSTITUTION_PATHS.list, institutionRoutes),
          guarded(LITURGY_PATHS.list, liturgyCalendarRoutes),
          guarded(ORGANIZATION_PATHS.list, organizationRoutes),
          guarded(ORGANIZATION_PATHS.accessRights, organizationAccessRightRoutes),
          guarded(PARISH_PATHS.list, parishRoutes),
          guarded(SEMINARY_PATHS.list, seminaryRoutes),
          guarded(ROLE_PATHS.list, roleRoutes),
          guarded(USER_RIGHTS_PATH, userRightRoutes),
          guarded(USER_PATHS.list, userRoutes),
          ...profileRoutes,
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
])
