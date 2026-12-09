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
 * Keeps a signed-in person off the sign-in screens (`/login`, `/forgot-password`). A staff user is sent to the page they came from (a member page excepted, see below), or to the Dashboard; a member of the event portal to the
 * event page they came from, or to Find Events. A staff session without a member session that arrives from a member page (the checkout) stays on the sign-in screen, so the visitor can sign in with a member account instead of looping between the two guards. Without a session the screen opens as usual. The same rules as the sign-in form, so the redirect that follows a successful sign-in lands where
 * the form would have sent the person.
 */
export function RedirectIfSignedIn() {
  const staffToken = useSession((s) => s.token)
  const memberToken = useParticipantSession((s) => s.token)
  const returnState = useLocation().state as ReturnState | null
  const from = returnState?.from
  const memberPage = isMemberPage(from)
  if (memberToken && memberPage) return <Navigate to={from} replace state={returnState?.fromState} />
  if (staffToken && !memberPage) return <Navigate to={from ?? '/'} replace />
  // A staff session alone cannot open a member page (the checkout): bounce back to it would loop with the member guard, so the sign-in screen opens for a member account.
  if (!staffToken && memberToken) return <Navigate to="/find-events" replace />
  return <Outlet />
}
