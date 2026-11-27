import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { PageSpinner } from '@app/components/ui'
import { activityRoutes } from '@modules/activities'
import { anointingRoutes } from '@modules/anointing'
import { archivedMemberRoutes } from '@modules/archived-members'
import { auditReportRoutes } from '@modules/audit-report'
import { forgotPasswordRoute, loginRoute } from '@modules/authentication/routes'
import { announcementRoutes } from '@modules/announcements'
import { autoLoginRoutes } from '@modules/auto-login'
import { cfrLaunchRoutes } from '@modules/cfr-launch'
import { baptismRoutes } from '@modules/baptism'
import { baseCommunityRoutes } from '@modules/base-communities'
import { churchProfileRoutes } from '@modules/church-profile'
import { confirmationRoutes } from '@modules/confirmation'
import { connectCardRoutes } from '@modules/connect-cards'
import { dailyReadingRoutes } from '@modules/daily-readings'
import { dashboardRoutes } from '@modules/dashboard'
import { dataAcquisitionRoutes } from '@modules/data-acquisition'
import { eucharistRoutes } from '@modules/eucharist'
import { eventRoutes } from '@modules/events'
import { familyRoutes } from '@modules/families'
import { familyImportRoutes } from '@modules/family-import'
import { funeralRoutes } from '@modules/funeral'
import { generalSettingRoutes } from '@modules/general-settings'
import { institutionRoutes } from '@modules/institutions'
import { liturgyCalendarRoutes } from '@modules/liturgy-calendar'
import { massRequestRoutes } from '@modules/mass-requests'
import { massScheduleRoutes } from '@modules/mass-schedule'
import { matrimonyRoutes } from '@modules/matrimony'
import { meetingRoutes } from '@modules/meetings'
import { memberRoutes } from '@modules/members'
import { ministryRoutes } from '@modules/ministries'
import { missionParishRoutes } from '@modules/mission-parishes'
import { myMinistryRoutes } from '@modules/my-ministries'
import { newsRoutes } from '@modules/news'
import { newsletterRoutes } from '@modules/newsletters'
import { circularRoutes } from '@modules/circulars'
import { NotificationBell, notificationRoutes } from '@modules/notifications'
import { ourPastorsRoutes } from '@modules/our-pastors'
import { parish360Routes } from '@modules/parish-360'
import { parishProfileRoutes } from '@modules/parish-profile'
import { pastorMessageRoutes } from '@modules/pastor-message'
import { placeholderRoutes } from '@modules/placeholder/routes'
import { postRoutes } from '@modules/posts'
import { profileRoutes } from '@modules/profile'
import { programRoutes } from '@modules/programs'
import { publicRegistrationRoute } from '@modules/public-registration'
import { registrationRoutes } from '@modules/registrations'
import { religiousCongregationRoutes } from '@modules/religious-congregations'
import { religiousPeopleRoutes } from '@modules/religious-people'
import { reportRoutes } from '@modules/reports'
import { customReportRoutes } from '@modules/custom-reports'
import { sacramentImportRoutes } from '@modules/sacrament-import'
import { songRoutes } from '@modules/songs'
import { staffRoutes } from '@modules/staff'
import { staffImportRoutes } from '@modules/staff-import'
import { surveyFormRoutes } from '@modules/survey-form'
import { surveyRoutes } from '@modules/surveys'
import { userRightRoutes } from '@modules/user-rights'
import { virtualStoreRoutes } from '@modules/virtual-store'
import { worshipPlannerRoutes } from '@modules/worship-planner'

/** The router only assembles: each module owns its routes (`modules/{feature}/routes`) and lazy-loads its pages. */
export const router = createBrowserRouter([
  { ...loginRoute, HydrateFallback: PageSpinner },
  { ...forgotPasswordRoute, HydrateFallback: PageSpinner },
  { ...publicRegistrationRoute, HydrateFallback: PageSpinner },
  ...autoLoginRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  ...cfrLaunchRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  {
    element: <RequireAuth />,
    HydrateFallback: PageSpinner,
    children: [
      {
        path: '/',
        element: <AppLayout headerActions={<NotificationBell />} />,
        children: [
          ...dashboardRoutes,
          ...parish360Routes,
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
          ...religiousCongregationRoutes,
          ...ministryRoutes,
          ...baseCommunityRoutes,
          ...programRoutes,
          ...activityRoutes,
          ...meetingRoutes,
          ...myMinistryRoutes,
          ...dailyReadingRoutes,
          ...songRoutes,
          ...massScheduleRoutes,
          ...massRequestRoutes,
          ...liturgyCalendarRoutes,
          ...worshipPlannerRoutes,
          ...pastorMessageRoutes,
          ...announcementRoutes,
          ...newsRoutes,
          ...eventRoutes,
          ...newsletterRoutes,
          ...circularRoutes,
          ...connectCardRoutes,
          ...postRoutes,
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
          ...virtualStoreRoutes,
          ...placeholderRoutes,
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
])
