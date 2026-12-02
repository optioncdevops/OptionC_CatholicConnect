import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { PortalLayout } from '@app/components/layout'
import { useParticipantSession } from '@modules/participant-session'

/** The links of the header of the public pages: Find Events and My Events, both only for a signed-in member (a visitor who came by an event's link sees only that event). */
const PARTICIPANT_NAV = [{ label: 'Find Events', to: '/find-events', requiresAuth: true }, { label: 'My Events', to: '/my-events', requiresAuth: true }] as const

/** The sign-in page of the participant: the one login page of the app, which opens the events for a member and everything for staff. */
export const PARTICIPANT_SIGN_IN_PATH = '/login'

/** The shell of the public pages: the portal header over the participant session (not the staff session of this app). */
export function ParticipantShell() {
  const token = useParticipantSession((s) => s.token)
  const user = useParticipantSession((s) => s.user)
  const logout = useParticipantSession((s) => s.logout)
  return <PortalLayout nav={PARTICIPANT_NAV} changePasswordPath="/change-password" signInPath={PARTICIPANT_SIGN_IN_PATH} token={token} user={user} onSignOut={logout} />
}

/** Sends a visitor without a participant session to the sign-in page and brings them back (with the page's own state) after. */
export function RequireParticipant() {
  const token = useParticipantSession((s) => s.token)
  const location = useLocation()
  return token ? <Outlet /> : <Navigate to={PARTICIPANT_SIGN_IN_PATH} replace state={{ from: location.pathname, fromState: location.state as unknown }} />
}
