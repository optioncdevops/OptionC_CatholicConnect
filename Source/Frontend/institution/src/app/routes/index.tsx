import { createBrowserRouter, type RouteObject } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { RouteErrorPage } from '@app/components/layout/RouteErrorPage'
import { PageSpinner } from '@app/components/ui'
import { authenticationRoutes } from '@modules/authentication'
import { dashboardRoutes } from '@modules/dashboard'
import { complianceRenewalRoutes } from '@modules/institution/compliance-renewals'
import { documentRoutes } from '@modules/institution/documents'
import { institutionProfileRoutes } from '@modules/institution/institution-profile'
import { jobRoleRoutes } from '@modules/institution/job-roles'
import { staffRoutes } from '@modules/institution/staff'
import { placeholderRoutes } from '@modules/placeholder/routes'
import { profileRoutes } from '@modules/profile'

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
          ...profileRoutes,
          ...institutionProfileRoutes,
          ...jobRoleRoutes,
          ...documentRoutes,
          ...staffRoutes,
          ...complianceRenewalRoutes,
          ...placeholderRoutes,
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
]

/** Every route sits under one parent whose error page is shown when a page or its file cannot be loaded. */
export const router = createBrowserRouter([{ errorElement: <RouteErrorPage />, HydrateFallback: PageSpinner, children: appRoutes }])
