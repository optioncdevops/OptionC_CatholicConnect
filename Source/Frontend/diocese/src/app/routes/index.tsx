import { createBrowserRouter, type RouteObject } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { RouteErrorPage } from '@app/components/layout/RouteErrorPage'
import { PageSpinner } from '@app/components/ui'
import { AIAssistantButton } from '@modules/ai-assistant'
import { loginRoute } from '@modules/authentication/routes'
import { announcementRoutes } from '@modules/communication/announcements'
import { autoLoginRoutes } from '@modules/auto-login'
import { cfrLaunchRoutes } from '@modules/cfr-launch'
import { bishopMessageRoutes } from '@modules/communication/bishop-message'
import { catholicSchoolRoutes } from '@modules/diocese/catholic-schools'
import { circularRoutes } from '@modules/communication/circulars'
import { congregationRoutes } from '@modules/diocese/congregations'
import { dashboardRoutes } from '@modules/dashboard/routes'
import { dataAcquisitionRoutes } from '@modules/administration/data-acquisition'
import { dataRequestRoutes } from '@modules/communication/data-requests'
import { dioceseRoutes } from '@modules/diocese/diocese'
import { eventRoutes } from '@modules/communication/events'
import { fileLibraryRoutes } from '@modules/administration/file-library'
import { generalSettingRoutes } from '@modules/administration/general-settings'
import { reportSettingRoutes } from '@modules/administration/report-settings'
import { instituteRoutes } from '@modules/diocese/institutes'
import { institutionRoutes } from '@modules/diocese/institutions'
import { seminaryRoutes } from '@modules/seminaries'
import { ministryRoutes } from '@modules/ministries/ministries'
import { ministryGroupRoutes } from '@modules/ministries/ministry-groups'
import { clusterRoutes } from '@modules/diocese/clusters'
import { newsRoutes } from '@modules/communication/news'
import { newsletterRoutes } from '@modules/communication/newsletters'
import { notificationRoutes } from '@modules/communication/notifications'
import { parishRoutes } from '@modules/diocese/parishes'
import { passwordResetRoutes } from '@modules/password-reset'
import { pastorTransferRoutes } from '@modules/directory/pastor-transfer'
import { clergyAssignmentRoutes } from '@modules/directory/clergy-assignments'
import { placeholderRoutes } from '@modules/placeholder/routes'
import { priestRoutes } from '@modules/directory/priests'
import { profileRoutes } from '@modules/profile'
import { religiousPeopleRoutes } from '@modules/directory/religious-people'
import { reportRoutes } from '@modules/reports/reports'
import { schoolGroupRoutes } from '@modules/administration/school-groups'
import { schoolReportRoutes } from '@modules/reports/school-reports'
import { staffRoutes } from '@modules/directory/staff'
import { trainingRoutes } from '@modules/administration/training'
import { userRightRoutes } from '@modules/administration/user-rights'
import { vicariateRoutes } from '@modules/diocese/vicariates'

/** The router only assembles: each module owns its routes (`modules/{feature}/routes/index.tsx`, exported by its barrel) and lazy-loads its pages. */
const appRoutes: RouteObject[] = [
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
        element: <AppLayout headerActions={<AIAssistantButton />} />,
        children: [...dashboardRoutes, ...dioceseRoutes, ...vicariateRoutes, ...parishRoutes, ...clusterRoutes, ...instituteRoutes, ...institutionRoutes, ...seminaryRoutes, ...congregationRoutes, ...priestRoutes, ...religiousPeopleRoutes, ...staffRoutes, ...pastorTransferRoutes, ...clergyAssignmentRoutes, ...ministryRoutes, ...ministryGroupRoutes, ...generalSettingRoutes, ...reportSettingRoutes, ...userRightRoutes, ...dataAcquisitionRoutes, ...profileRoutes, ...announcementRoutes, ...newsRoutes, ...eventRoutes, ...newsletterRoutes, ...circularRoutes, ...bishopMessageRoutes, ...reportRoutes, ...catholicSchoolRoutes, ...schoolGroupRoutes, ...notificationRoutes, ...dataRequestRoutes, ...fileLibraryRoutes, ...trainingRoutes, ...schoolReportRoutes, ...placeholderRoutes, { path: '*', element: <NotFoundPage /> }],
      },
    ],
  },
]

/** Every route sits under one parent whose error page is shown when a page or its file cannot be loaded. */
export const router = createBrowserRouter([{ errorElement: <RouteErrorPage />, HydrateFallback: PageSpinner, children: appRoutes }])
