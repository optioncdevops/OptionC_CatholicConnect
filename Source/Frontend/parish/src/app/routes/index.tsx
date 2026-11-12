import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { PageSpinner } from '@app/components/ui'
import { archivedMemberRoutes } from '@modules/archived-members'
import { forgotPasswordRoute, loginRoute } from '@modules/authentication/routes'
import { churchProfileRoutes } from '@modules/church-profile'
import { familyRoutes } from '@modules/families'
import { familyImportRoutes } from '@modules/family-import'
import { showcaseRoutes } from '@modules/components-showcase/routes'
import { dashboardRoutes } from '@modules/dashboard/routes'
import { dataAcquisitionRoutes } from '@modules/data-acquisition'
import { generalSettingRoutes } from '@modules/general-settings'
import { institutionRoutes } from '@modules/institutions'
import { memberRoutes } from '@modules/members'
import { missionParishRoutes } from '@modules/mission-parishes'
import { ourPastorsRoutes } from '@modules/our-pastors'
import { parishProfileRoutes } from '@modules/parish-profile'
import { placeholderRoutes } from '@modules/placeholder/routes'
import { profileRoutes } from '@modules/profile'
import { religiousPeopleRoutes } from '@modules/religious-people'
import { staffRoutes } from '@modules/staff'
import { staffImportRoutes } from '@modules/staff-import'
import { userRightRoutes } from '@modules/user-rights'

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
          ...userRightRoutes,
          ...dataAcquisitionRoutes,
          ...generalSettingRoutes,
          ...profileRoutes,
          ...churchProfileRoutes,
          ...parishProfileRoutes,
          ...missionParishRoutes,
          ...familyRoutes,
          ...memberRoutes,
          ...archivedMemberRoutes,
          ...staffRoutes,
          ...staffImportRoutes,
          ...familyImportRoutes,
          ...religiousPeopleRoutes,
          ...institutionRoutes,
          ...ourPastorsRoutes,
          ...placeholderRoutes,
          ...showcaseRoutes,
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
])
