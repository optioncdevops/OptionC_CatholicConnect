import { createBrowserRouter, type RouteObject } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { RouteErrorPage } from '@app/components/layout/RouteErrorPage'
import { PageSpinner } from '@app/components/ui'
import { categoryRoutes } from '@modules/administration/categories'
import { commitmentRoutes } from '@modules/my-activities/commitments'
import { donationRoutes } from '@modules/administration/donations'
import { NotificationBell, dashboardRoutes } from '@modules/dashboard'
import { donorRoutes } from '@modules/administration/donors'
import { eventRoutes } from '@modules/administration/events'
import { feedbackRoutes } from '@modules/feedback'
import { failedDonationRoutes, givingRoutes } from '@modules/my-activities/giving'
import { groupRoutes } from '@modules/my-information/groups'
import { membershipRoutes } from '@modules/my-information/organization'
import { passwordPublicRoutes, passwordRoutes } from '@modules/password'
import { placeholderRoutes } from '@modules/placeholder/routes'
import { pledgeRoutes } from '@modules/pledges'
import { failedDonationByRoleRoute, reportRoutes } from '@modules/reports'
import { shareRoutes } from '@modules/share'
import { signInRoutes } from '@modules/sign-in'
import { signUpRoutes } from '@modules/sign-up'
import { subscriptionRoutes } from '@modules/subscription'
import { surveyPublicRoutes, surveyRoutes } from '@modules/surveys'
import { treeRoutes } from '@modules/my-activities/trees'
import { wishlistRoutes } from '@modules/my-activities/wishlist'

/**
 * The router only assembles: each module owns its routes and lazy-loads its pages. The Donor app signs in with its own module (`sign-in`, with the
 * organisation chooser) instead of the shared `authentication` pages; the share link landing (`/share/{token}`) and the survey link landing (`/survey/{token}`) are public like the sign-in. Inside the layout, `placeholderRoutes` is the catch-all: "Coming Soon" for a
 * menu path not built yet, "Not Found" for any other. `/failed-donation` renders by role: the `reports` route (the Admin report) holds the `giving`
 * module's donor page as its index child. The layout's header slot holds the donor's notification bell (it draws nothing for another role).
 */
const appRoutes: RouteObject[] = [
  ...signInRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  ...passwordPublicRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  ...signUpRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  ...shareRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  ...surveyPublicRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  {
    element: <RequireAuth />,
    HydrateFallback: PageSpinner,
    children: [
      {
        path: '/',
        element: <AppLayout headerActions={<NotificationBell />} />,
        children: [...dashboardRoutes, ...passwordRoutes, ...donorRoutes, ...groupRoutes, ...membershipRoutes, ...subscriptionRoutes, ...eventRoutes, ...categoryRoutes, ...donationRoutes, ...pledgeRoutes, ...commitmentRoutes, ...givingRoutes, ...wishlistRoutes, ...treeRoutes, ...feedbackRoutes, ...surveyRoutes, ...reportRoutes, { ...failedDonationByRoleRoute, children: failedDonationRoutes }, ...placeholderRoutes],
      },
    ],
  },
]

/** Every route sits under one parent whose error page is shown when a page or its file cannot be loaded. */
export const router = createBrowserRouter([{ errorElement: <RouteErrorPage />, HydrateFallback: PageSpinner, children: appRoutes }])
