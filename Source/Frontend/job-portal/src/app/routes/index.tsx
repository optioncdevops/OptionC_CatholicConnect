import { createBrowserRouter, Navigate, Outlet, type RouteObject } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { RouteErrorPage } from '@app/components/layout/RouteErrorPage'
import { PageSpinner } from '@app/components/ui'
import { isPosterRole, isSeekerRole } from '@app/config/app.config'
import { useSession } from '@app/stores/sessionStore'
import { dashboardRoutes } from '@modules/dashboard'
import { applicantRoutes } from '@modules/hiring/applicants'
import { employerProfileRoutes } from '@modules/hiring/employer-profile'
import { formTemplateRoutes } from '@modules/hiring/form-templates'
import { jobRoutes } from '@modules/hiring/jobs'
import { reportRoutes } from '@modules/hiring/reports'
import { talentRoutes } from '@modules/hiring/talent'
import { NoticeBell, noticeRoutes } from '@modules/notices'
import { placeholderRoutes } from '@modules/placeholder/routes'
import { applicationRoutes } from '@modules/seeker/applications'
import { invitationRoutes } from '@modules/seeker/invitations'
import { jobSearchRoutes } from '@modules/seeker/job-search'
import { preferenceRoutes } from '@modules/seeker/preferences'
import { profileRoutes } from '@modules/seeker/profile'
import { resumeRoutes } from '@modules/seeker/resumes'
import { accountRoutes, SessionRefresh, signInRoutes, SwitchAccountButton } from '@modules/sign-in'

/**
 * The guard of the poster pages (Hiring > My Jobs, Applicants (JP5), Talent Search and Sent Invitations (JP7), Reports (JP9), Form Templates and Employer Profile): a poster (`isPosterRole`) sees them, a Job Seeker is sent to the dashboard. The menu
 * hides them for a Job Seeker and the API answers a 403 anyway; this keeps a typed address from opening an empty page.
 */
function PosterOnly() {
  const roleId = useSession((state) => state.user?.roleId)
  return isPosterRole(roleId) ? <Outlet /> : <Navigate to="/" replace />
}

/**
 * The guard of the seeker pages (Seeker > My Profile, My Résumés and Job Preferences, JP3; Find Jobs, the job and Employer pages, Saved Jobs, Recently
 * Viewed, Apply and My Applications, JP4; Jobs For You, Job Alerts and Alert Jobs, JP6; My Invitations, JP7): a Job Seeker (`isSeekerRole`) sees them, a poster is sent to the
 * dashboard. The menu hides them for a poster and the API answers a 403 anyway; this keeps a typed address from opening an empty page.
 */
function SeekerOnly() {
  const roleId = useSession((state) => state.user?.roleId)
  return isSeekerRole(roleId) ? <Outlet /> : <Navigate to="/" replace />
}

/**
 * The router only assembles: each module owns its routes (`modules/{feature}/routes`) and lazy-loads its pages. The signed-in part reads the session again
 * once (`SessionRefresh`) and the top bar has the Notices bell (JP5, every role) and the Switch Account button of a person with several accounts.
 */
const appRoutes: RouteObject[] = [
  ...signInRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  {
    element: <RequireAuth />,
    HydrateFallback: PageSpinner,
    children: [
      {
        element: <SessionRefresh />,
        children: [
          {
            path: '/',
            element: <AppLayout headerActions={<><NoticeBell /><SwitchAccountButton /></>} />,
            children: [
              ...dashboardRoutes,
              ...accountRoutes,
              ...noticeRoutes,
              { element: <PosterOnly />, children: [...jobRoutes, ...applicantRoutes, ...talentRoutes, ...reportRoutes, ...formTemplateRoutes, ...employerProfileRoutes] },
              { element: <SeekerOnly />, children: [...profileRoutes, ...resumeRoutes, ...preferenceRoutes, ...jobSearchRoutes, ...applicationRoutes, ...invitationRoutes] },
              ...placeholderRoutes,
              { path: '*', element: <NotFoundPage /> },
            ],
          },
        ],
      },
    ],
  },
]

/** Every route sits under one parent whose error page is shown when a page or its file cannot be loaded. */
export const router = createBrowserRouter([{ errorElement: <RouteErrorPage />, HydrateFallback: PageSpinner, children: appRoutes }])
