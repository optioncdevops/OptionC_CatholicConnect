import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { PageSpinner } from '@app/components/ui'
import { loginRoute } from '@modules/authentication/routes'
import { announcementRoutes } from '@modules/announcements'
import { autoLoginRoutes } from '@modules/auto-login'
import { cfrLaunchRoutes } from '@modules/cfr-launch'
import { bishopMessageRoutes } from '@modules/bishop-message'
import { catholicSchoolRoutes } from '@modules/catholic-schools'
import { circularRoutes } from '@modules/circulars'
import { congregationRoutes } from '@modules/congregations'
import { dashboardRoutes } from '@modules/dashboard/routes'
import { dataAcquisitionRoutes } from '@modules/data-acquisition'
import { dataRequestRoutes } from '@modules/data-requests'
import { dioceseRoutes } from '@modules/diocese'
import { eventRoutes } from '@modules/events'
import { fileLibraryRoutes } from '@modules/file-library'
import { generalSettingRoutes } from '@modules/general-settings'
import { instituteRoutes } from '@modules/institutes'
import { institutionRoutes } from '@modules/institutions'
import { ministryRoutes } from '@modules/ministries'
import { ministryGroupRoutes } from '@modules/ministry-groups'
import { missionParishRoutes } from '@modules/mission-parishes'
import { newsRoutes } from '@modules/news'
import { newsletterRoutes } from '@modules/newsletters'
import { notificationRoutes } from '@modules/notifications'
import { parishRoutes } from '@modules/parishes'
import { passwordResetRoutes } from '@modules/password-reset'
import { pastorTransferRoutes } from '@modules/pastor-transfer'
import { placeholderRoutes } from '@modules/placeholder/routes'
import { priestRoutes } from '@modules/priests'
import { profileRoutes } from '@modules/profile'
import { religiousPeopleRoutes } from '@modules/religious-people'
import { reportRoutes } from '@modules/reports'
import { schoolGroupRoutes } from '@modules/school-groups'
import { schoolReportRoutes } from '@modules/school-reports'
import { staffRoutes } from '@modules/staff'
import { supportRoutes } from '@modules/support'
import { trainingRoutes } from '@modules/training'
import { userRightRoutes } from '@modules/user-rights'
import { vicariateRoutes } from '@modules/vicariates'

/** The router only assembles: each module owns its routes (`modules/{feature}/routes/index.tsx`, exported by its barrel) and lazy-loads its pages. */
export const router = createBrowserRouter([
  { ...loginRoute, HydrateFallback: PageSpinner },
  ...passwordResetRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  ...autoLoginRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  ...cfrLaunchRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  {
    element: <RequireAuth />,
    HydrateFallback: PageSpinner,
    children: [
      {
        path: '/',
        element: <AppLayout />,
        children: [...dashboardRoutes, ...dioceseRoutes, ...vicariateRoutes, ...parishRoutes, ...missionParishRoutes, ...instituteRoutes, ...institutionRoutes, ...congregationRoutes, ...priestRoutes, ...religiousPeopleRoutes, ...staffRoutes, ...pastorTransferRoutes, ...ministryRoutes, ...ministryGroupRoutes, ...generalSettingRoutes, ...userRightRoutes, ...dataAcquisitionRoutes, ...profileRoutes, ...announcementRoutes, ...newsRoutes, ...eventRoutes, ...newsletterRoutes, ...circularRoutes, ...bishopMessageRoutes, ...reportRoutes, ...catholicSchoolRoutes, ...schoolGroupRoutes, ...notificationRoutes, ...dataRequestRoutes, ...fileLibraryRoutes, ...trainingRoutes, ...supportRoutes, ...schoolReportRoutes, ...placeholderRoutes, { path: '*', element: <NotFoundPage /> }],
      },
    ],
  },
])
