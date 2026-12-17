import { createBrowserRouter, type RouteObject } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { RouteErrorPage } from '@app/components/layout/RouteErrorPage'
import { PageSpinner } from '@app/components/ui'
import { RedirectIfSignedIn } from '@modules/authentication/components/RedirectIfSignedIn'
import { launchRoute, loginRoute } from '@modules/authentication/routes'
import { bookingRoutes } from '@modules/bookings'
import { passwordGuestRoutes, passwordLinkRoutes } from '@modules/password'
import { participantAccountProtectedRoutes, participantAccountRoutes, ParticipantShell, RequireParticipant } from '@modules/participant-account'
import { participantSurveyRoutes } from '@modules/participant-surveys'
import { publicEventRoutes } from '@modules/public-events'
import { dashboardRoutes } from '@modules/dashboard/routes'
import { attendeeRoutes } from '@modules/event-operations/attendees'
import { badgeRoutes } from '@modules/event-operations/badges'
import { budgetRoutes } from '@modules/event-operations/budgets'
import { checkInRoutes } from '@modules/event-operations/check-in'
import { checklistRoutes } from '@modules/event-operations/checklist'
import { contactRoutes } from '@modules/settings/contacts'
import { userRoutes } from '@modules/settings/users'
import { participantRoutes } from '@modules/participants'
import { roleRightRoutes } from '@modules/settings/role-rights'
import { roleRoutes } from '@modules/settings/roles'
import { discountRoutes } from '@modules/event-operations/discounts'
import { donationRoutes } from '@modules/event-operations/donations'
import { evaluationRoutes } from '@modules/event-management/evaluations'
import { eventRoutes } from '@modules/event-management/events'
import { eventsCalendarRoutes } from '@modules/events-calendar/routes'
import { eventSettingRoutes } from '@modules/event-operations/event-settings'
import { inKindGiftRoutes } from '@modules/event-operations/in-kind-gifts'
import { liveStreamRoutes } from '@modules/event-operations/live-streaming'
import { orderRoutes } from '@modules/orders'
import { organizationProfileRoutes } from '@modules/settings/organization-profile'
import { profileRoutes } from '@modules/profile'
import { photoGalleryRoutes } from '@modules/event-operations/photo-gallery'
import { placeholderRoutes } from '@modules/placeholder/routes'
import { promotionRoutes } from '@modules/promotions'
import { registrationFormRoutes } from '@modules/event-operations/registration-form'
import { speakerRoutes } from '@modules/event-operations/speakers'
import { sponsorRoutes } from '@modules/event-operations/sponsors'
import { supportDataRoutes } from '@modules/support-data'
import { surveyRoutes } from '@modules/surveys'
import { ticketRoutes } from '@modules/event-operations/tickets'

/** The router only assembles: each module owns its routes (`modules/{feature}/routes.tsx`) and lazy-loads its pages. */
const appRoutes: RouteObject[] = [
  // The sign-in screens: a signed-in person is sent to the Dashboard (or Find Events for a member) instead of seeing them (defect D55).
  { element: <RedirectIfSignedIn />, HydrateFallback: PageSpinner, children: [{ ...loginRoute, HydrateFallback: PageSpinner }, ...passwordGuestRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner }))] },
  { ...launchRoute, HydrateFallback: PageSpinner },
  ...passwordLinkRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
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
        children: [...dashboardRoutes, ...supportDataRoutes, ...eventRoutes, ...eventsCalendarRoutes, ...eventSettingRoutes, ...organizationProfileRoutes, ...profileRoutes, ...speakerRoutes, ...sponsorRoutes, ...photoGalleryRoutes, ...registrationFormRoutes, ...ticketRoutes, ...orderRoutes, ...attendeeRoutes, ...checkInRoutes, ...badgeRoutes, ...discountRoutes, ...promotionRoutes, ...surveyRoutes, ...evaluationRoutes, ...budgetRoutes, ...checklistRoutes, ...contactRoutes, ...userRoutes, ...participantRoutes, ...roleRoutes, ...roleRightRoutes, ...liveStreamRoutes, ...donationRoutes, ...inKindGiftRoutes, ...placeholderRoutes, { path: '*', element: <NotFoundPage /> }],
      },
    ],
  },
]

/** Every route sits under one parent whose error page is shown when a page or its file cannot be loaded. */
export const router = createBrowserRouter([{ errorElement: <RouteErrorPage />, HydrateFallback: PageSpinner, children: appRoutes }])
