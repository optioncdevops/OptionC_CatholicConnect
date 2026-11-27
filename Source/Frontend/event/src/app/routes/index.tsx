import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { PageSpinner } from '@app/components/ui'
import { launchRoute, loginRoute } from '@modules/authentication/routes'
import { bookingRoutes } from '@modules/bookings'
import { participantAccountProtectedRoutes, participantAccountRoutes, ParticipantShell, RequireParticipant } from '@modules/participant-account'
import { participantSurveyRoutes } from '@modules/participant-surveys'
import { publicEventRoutes } from '@modules/public-events'
import { dashboardRoutes } from '@modules/dashboard/routes'
import { attendeeRoutes } from '@modules/attendees'
import { badgeRoutes } from '@modules/badges'
import { budgetRoutes } from '@modules/budgets'
import { checkInRoutes } from '@modules/check-in'
import { checklistRoutes } from '@modules/checklist'
import { contactRoutes } from '@modules/contacts'
import { userRoutes } from '@modules/users'
import { roleRightRoutes } from '@modules/role-rights'
import { roleRoutes } from '@modules/roles'
import { discountRoutes } from '@modules/discounts'
import { donationRoutes } from '@modules/donations'
import { evaluationRoutes } from '@modules/evaluations'
import { eventRoutes } from '@modules/events'
import { eventsCalendarRoutes } from '@modules/events-calendar/routes'
import { eventSettingRoutes } from '@modules/event-settings'
import { inKindGiftRoutes } from '@modules/in-kind-gifts'
import { liveStreamRoutes } from '@modules/live-streaming'
import { orderRoutes } from '@modules/orders'
import { organizationProfileRoutes } from '@modules/organization-profile'
import { profileRoutes } from '@modules/profile'
import { photoGalleryRoutes } from '@modules/photo-gallery'
import { placeholderRoutes } from '@modules/placeholder/routes'
import { promotionRoutes } from '@modules/promotions'
import { registrationFormRoutes } from '@modules/registration-form'
import { speakerRoutes } from '@modules/speakers'
import { sponsorRoutes } from '@modules/sponsors'
import { supportDataRoutes } from '@modules/support-data'
import { surveyRoutes } from '@modules/surveys'
import { ticketRoutes } from '@modules/tickets'

/** The router only assembles: each module owns its routes (`modules/{feature}/routes.tsx`) and lazy-loads its pages. */
export const router = createBrowserRouter([
  { ...loginRoute, HydrateFallback: PageSpinner },
  { ...launchRoute, HydrateFallback: PageSpinner },
  {
    element: <ParticipantShell />,
    HydrateFallback: PageSpinner,
    children: [
      ...publicEventRoutes,
      ...participantAccountRoutes,
      { element: <RequireParticipant />, children: [...participantAccountProtectedRoutes, ...bookingRoutes, ...participantSurveyRoutes] },
    ],
  },
  {
    element: <RequireAuth />,
    HydrateFallback: PageSpinner,
    children: [
      {
        path: '/',
        element: <AppLayout />,
        children: [...dashboardRoutes, ...supportDataRoutes, ...eventRoutes, ...eventsCalendarRoutes, ...eventSettingRoutes, ...organizationProfileRoutes, ...profileRoutes, ...speakerRoutes, ...sponsorRoutes, ...photoGalleryRoutes, ...registrationFormRoutes, ...ticketRoutes, ...orderRoutes, ...attendeeRoutes, ...checkInRoutes, ...badgeRoutes, ...discountRoutes, ...promotionRoutes, ...surveyRoutes, ...evaluationRoutes, ...budgetRoutes, ...checklistRoutes, ...contactRoutes, ...userRoutes, ...roleRoutes, ...roleRightRoutes, ...liveStreamRoutes, ...donationRoutes, ...inKindGiftRoutes, ...placeholderRoutes, { path: '*', element: <NotFoundPage /> }],
      },
    ],
  },
])


