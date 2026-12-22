import { createBrowserRouter, type RouteObject } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { RouteErrorPage } from '@app/components/layout/RouteErrorPage'
import { PageSpinner } from '@app/components/ui'
import { AIAssistantButton } from '@modules/ai-assistant'
import { activityRoutes } from '@modules/ministries/activities'
import { anointingRoutes } from '@modules/sacramental-register/anointing'
import { archivedMemberRoutes } from '@modules/people/archived-members'
import { auditReportRoutes } from '@modules/church-health/audit-report'
import { forgotPasswordRoute, loginRoute } from '@modules/authentication/routes'
import { announcementRoutes } from '@modules/communication/announcements'
import { autoLoginRoutes } from '@modules/auto-login'
import { cfrLaunchRoutes } from '@modules/cfr-launch'
import { baptismRoutes } from '@modules/sacramental-register/baptism'
import { churchProfileRoutes } from '@modules/parish/church-profile'
import { confirmationRoutes } from '@modules/sacramental-register/confirmation'
import { connectCardRoutes } from '@modules/communication/connect-cards'
import { dailyReadingRoutes } from '@modules/worship-and-scheduling/daily-readings'
import { dashboardRoutes } from '@modules/dashboard'
import { clusterDashboardRoutes } from '@modules/cluster-dashboard'
import { dataAcquisitionRoutes } from '@modules/administration/data-acquisition'
import { eucharistRoutes } from '@modules/sacramental-register/eucharist'
import { eventRoutes } from '@modules/communication/events'
import { familyRoutes } from '@modules/people/families'
import { householdRoutes } from '@modules/people/households'
import { familyImportRoutes } from '@modules/people/family-import'
import { familyProfileRoutes } from '@modules/my-family/family-profile'
import { myParishProfileRoutes } from '@modules/my-family/my-parish-profile'
import { sacramentalRecordRoutes } from '@modules/my-family/sacramental-records'
import { certificateRequestRoutes } from '@modules/my-family/certificate-requests'
import { sacramentApplicationRoutes } from '@modules/my-family/sacrament-applications'
import { myHouseholdRoutes } from '@modules/my-family/my-household'
import { certificateApprovalRoutes } from '@modules/certificate-approvals'
import { myFamilyTransferRoutes } from '@modules/my-family/family-transfer'
import { familyFormationRoutes } from '@modules/family-formations'
import { funeralRoutes } from '@modules/sacramental-register/funeral'
import { generalSettingRoutes } from '@modules/administration/general-settings'
import { censusFigureRoutes } from '@modules/administration/census-figures'
import { reportSettingRoutes } from '@modules/administration/report-settings'
import { institutionRoutes } from '@modules/parish/institutions'
import { parishCalendarRoutes } from '@modules/worship-and-scheduling/parish-calendar'
import { massRequestRoutes } from '@modules/worship-and-scheduling/mass-requests'
import { massScheduleRoutes } from '@modules/worship-and-scheduling/mass-schedule'
import { matrimonyRoutes } from '@modules/sacramental-register/matrimony'
import { meetingRoutes } from '@modules/ministries/meetings'
import { memberRoutes } from '@modules/people/members'
import { ministryRoutes } from '@modules/ministries/ministries'
import { myMinistryRoutes } from '@modules/ministries/my-ministries'
import { newsRoutes } from '@modules/communication/news'
import { newsletterRoutes } from '@modules/communication/newsletters'
import { circularRoutes } from '@modules/communication/circulars'
import { communicationCenterRoutes } from '@modules/communication/communication-center'
import { NotificationBell, notificationRoutes } from '@modules/communication/notifications'
import { ourPastorsRoutes } from '@modules/parish/our-pastors'
import { parish360Routes } from '@modules/parish-360'
import { parishProfileRoutes } from '@modules/parish/parish-profile'
import { pastorMessageRoutes } from '@modules/communication/pastor-message'
import { placeholderRoutes } from '@modules/placeholder/routes'
import { postRoutes } from '@modules/communication/posts'
import { prayerRoutes } from '@modules/communication/prayer'
import { readingRoutes } from '@modules/communication/readings'
import { prayerContentRoutes } from '@modules/communication/prayer-content'
import { profileRoutes } from '@modules/profile'
import { programRoutes } from '@modules/ministries/programs'
import { publicRegistrationRoutes } from '@modules/public-registration'
import { registrationRoutes } from '@modules/registrations'
import { religiousCongregationRoutes } from '@modules/parish/religious-congregations'
import { communityDirectoryRoutes } from '@modules/parish/community-directory'
import { religiousPeopleRoutes } from '@modules/people/religious-people'
import { reportRoutes } from '@modules/reports/reports'
import { customReportRoutes } from '@modules/reports/custom-reports'
import { sacramentImportRoutes } from '@modules/sacramental-register/sacrament-import'
import { revokeTokenOnSignOut } from '@modules/session-end'
import { songRoutes } from '@modules/worship-and-scheduling/songs'
import { staffRoutes } from '@modules/people/staff'
import { staffImportRoutes } from '@modules/people/staff-import'
import { surveyFormRoutes } from '@modules/church-health/survey-form'
import { surveyRoutes } from '@modules/church-health/surveys'
import { userRightRoutes } from '@modules/administration/user-rights'
import { virtualStoreRoutes } from '@modules/virtual-store'
import { worshipPlannerRoutes } from '@modules/worship-and-scheduling/worship-planner'

/** The router only assembles: each module owns its routes (`modules/{feature}/routes`) and lazy-loads its pages. */
const appRoutes: RouteObject[] = [
  { ...loginRoute, HydrateFallback: PageSpinner },
  { ...forgotPasswordRoute, HydrateFallback: PageSpinner },
  ...publicRegistrationRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  ...autoLoginRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  ...cfrLaunchRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  {
    element: <RequireAuth />,
    HydrateFallback: PageSpinner,
    children: [
      {
        path: '/',
        element: <AppLayout headerActions={<><AIAssistantButton /><NotificationBell /></>} />,
        children: [
          ...dashboardRoutes,
          ...clusterDashboardRoutes,
          ...parish360Routes,
          ...userRightRoutes,
          ...dataAcquisitionRoutes,
          ...generalSettingRoutes,
          ...censusFigureRoutes,
          ...reportSettingRoutes,
          ...profileRoutes,
          ...churchProfileRoutes,
          ...parishProfileRoutes,
          ...familyRoutes,
          ...householdRoutes,
          ...familyProfileRoutes,
          ...myParishProfileRoutes,
          ...sacramentalRecordRoutes,
          ...certificateRequestRoutes,
          ...sacramentApplicationRoutes,
          ...myHouseholdRoutes,
          ...certificateApprovalRoutes,
          ...myFamilyTransferRoutes,
          ...familyFormationRoutes,
          ...memberRoutes,
          ...archivedMemberRoutes,
          ...staffRoutes,
          ...staffImportRoutes,
          ...familyImportRoutes,
          ...religiousPeopleRoutes,
          ...institutionRoutes,
          ...religiousCongregationRoutes,
          ...communityDirectoryRoutes,
          ...ministryRoutes,
          ...programRoutes,
          ...activityRoutes,
          ...meetingRoutes,
          ...myMinistryRoutes,
          ...dailyReadingRoutes,
          ...songRoutes,
          ...massScheduleRoutes,
          ...massRequestRoutes,
          ...parishCalendarRoutes,
          ...worshipPlannerRoutes,
          ...pastorMessageRoutes,
          ...announcementRoutes,
          ...newsRoutes,
          ...eventRoutes,
          ...newsletterRoutes,
          ...circularRoutes,
          ...connectCardRoutes,
          ...postRoutes,
          ...prayerRoutes,
          ...readingRoutes,
          ...prayerContentRoutes,
          ...surveyRoutes,
          ...surveyFormRoutes,
          ...auditReportRoutes,
          ...reportRoutes,
          ...customReportRoutes,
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
          ...communicationCenterRoutes,
          ...virtualStoreRoutes,
          ...placeholderRoutes,
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
]

/** Every route sits under one parent whose error page is shown when a page or its file cannot be loaded. */
export const router = createBrowserRouter([{ errorElement: <RouteErrorPage />, HydrateFallback: PageSpinner, children: appRoutes }])

revokeTokenOnSignOut()
