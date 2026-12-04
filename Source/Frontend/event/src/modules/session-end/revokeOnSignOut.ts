import axios from 'axios'
import { apiPath } from '@app/config/apiRoutes'
import { env } from '@app/config/env'
import { useSession } from '@app/stores/sessionStore'
import { useParticipantSession } from '@modules/participant-session/participantSessionStore'

/** Ends the session on the server (QA D68): the API puts the token on its deny list, so a copy of it is refused afterwards. */
const revoke = (token: string): void => {
  // The store has already forgotten the token, so it is sent explicitly; the answer does not matter (an expired token is refused with 401 and is no risk).
  void axios.post(apiPath('event', 'Session', 'SignOut'), null, { baseURL: env.apiBaseUrl.replace(/\/+$/, ''), headers: { Authorization: `Bearer ${token}` }, timeout: 10_000 }).catch(() => undefined)
}

/**
 * Watches the staff session and the participant session of this app: when either token goes away (Sign Out, a 401 or a role switch is not one: a switch replaces the token) the old
 * token is revoked on the server. Called once at start-up.
 */
export const revokeTokenOnSignOut = (): void => {
  useSession.subscribe((state, previous) => {
    if (previous.token && state.token === null) revoke(previous.token)
  })
  useParticipantSession.subscribe((state, previous) => {
    if (previous.token && state.token === null) revoke(previous.token)
  })
}
