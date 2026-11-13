import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { PageSpinner } from '@app/components/ui'
import { activityRoutes } from '@modules/activities'
import { anointingRoutes } from '@modules/anointing'
import { archivedMemberRoutes } from '@modules/archived-members'
import { forgotPasswordRoute, loginRoute } from '@modules/authentication/routes'
import { baptismRoutes } from '@modules/baptism'
import { baseCommunityRoutes } from '@modules/base-communities'
import { churchProfileRoutes } from '@modules/church-profile'
import { showcaseRoutes } from '@modules/components-showcase/routes'
import { confirmationRoutes } from '@modules/confirmation'
import { dailyReadingRoutes } from '@modules/daily-readings'
import { dashboardRoutes } from '@modules/dashboard/routes'
import { dataAcquisitionRoutes } from '@modules/data-acquisition'
import { eucharistRoutes } from '@modules/eucharist'
import { familyRoutes } from '@modules/families'
import { familyImportRoutes } from '@modules/family-import'
import { funeralRoutes } from '@modules/funeral'
import { generalSettingRoutes } from '@modules/general-settings'
import { institutionRoutes } from '@modules/institutions'
import { matrimonyRoutes } from '@modules/matrimony'
import { meetingRoutes } from '@modules/meetings'
import { memberRoutes } from '@modules/members'
import { ministryRoutes } from '@modules/ministries'
import { missionParishRoutes } from '@modules/mission-parishes'
import { myMinistryRoutes } from '@modules/my-ministries'
import { NotificationBell, notificationRoutes } from '@modules/notifications'
import { ourPastorsRoutes } from '@modules/our-pastors'
import { parishProfileRoutes } from '@modules/parish-profile'
import { placeholderRoutes } from '@modules/placeholder/routes'
import { profileRoutes } from '@modules/profile'
import { programRoutes } from '@modules/programs'
import { publicRegistrationRoute } from '@modules/public-registration'
import { registrationRoutes } from '@modules/registrations'
import { religiousPeopleRoutes } from '@modules/religious-people'
import { sacramentImportRoutes } from '@modules/sacrament-import'
import { songRoutes } from '@modules/songs'
import { staffRoutes } from '@modules/staff'
import { staffImportRoutes } from '@modules/staff-import'
import { userRightRoutes } from '@modules/user-rights'

/** The router only assembles: each module owns its routes (`modules/{feature}/routes`) and lazy-loads its pages. */
export const router = createBrowserRouter([
  { ...loginRoute, HydrateFallback: PageSpinner },
  { ...forgotPasswordRoute, HydrateFallback: PageSpinner },
  { ...publicRegistrationRoute, HydrateFallback: PageSpinner },
  {
    element: <RequireAuth />,
    HydrateFallback: PageSpinner,
    children: [
      {
        path: '/',
        element: <AppLayout headerActions={<NotificationBell />} />,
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
          ...ministryRoutes,
          ...baseCommunityRoutes,
          ...programRoutes,
          ...activityRoutes,
          ...meetingRoutes,
          ...myMinistryRoutes,
          ...dailyReadingRoutes,
          ...songRoutes,
          ...baptismRoutes,
          ...eucharistRoutes,
          ...confirmationRoutes,
          ...matrimonyRoutes,
          ...anointingRoutes,
          ...funeralRoutes,
          ...sacramentImportRoutes,
          ...ourPastorsRoutes,
          ...registrationRoutes,
          ...notificationRoutes,
          ...placeholderRoutes,
          ...showcaseRoutes,
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
])
