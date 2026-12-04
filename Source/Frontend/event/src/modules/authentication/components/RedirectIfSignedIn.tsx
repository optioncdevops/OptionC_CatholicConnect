import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useSession } from '@app/stores/sessionStore'
import { isMemberPage } from '@modules/participant-account'
import { useParticipantSession } from '@modules/participant-session'

/** Where a person is sent from a sign-in screen: the page they came from, as in `{ from, fromState }` of the location state. */
interface ReturnState {
  from?: string
  fromState?: unknown
}

/**
 * Keeps a signed-in person off the sign-in screens (`/login`, `/forgot-password`). A staff user is sent to the page they came from, or to the Dashboard; a member of the event portal to the
 * event page they came from, or to Find Events. Without a session the screen opens as usual. The same rules as the sign-in form, so the redirect that follows a successful sign-in lands where
 * the form would have sent the person.
 */
export function RedirectIfSignedIn() {
  const staffToken = useSession((s) => s.token)
  const memberToken = useParticipantSession((s) => s.token)
  const returnState = useLocation().state as ReturnState | null
  const from = returnState?.from
  if (staffToken) return <Navigate to={from ?? '/'} replace />
  if (memberToken) return <Navigate to={isMemberPage(from) ? from : '/find-events'} replace state={isMemberPage(from) ? returnState?.fromState : undefined} />
  return <Outlet />
}
