import { apiPath } from '@app/config/apiRoutes'
import { env } from '@app/config/env'
import { useSession } from '@app/stores/sessionStore'

/**
 * Ends the session on the server (`Session/SignOut`): the API puts the token on its deny list, so a copy of it is refused afterwards. It is a plain `fetch` with `keepalive`, not a call through
 * `httpClient`: the browser finishes it even when Sign Out leaves the app for the CFR login page, and the store has already forgotten the token, so it is sent explicitly.
 */
const revoke = (token: string): void => {
  // The answer does not matter: an expired token is refused with 401 and is no risk.
  void fetch(`${env.apiBaseUrl.replace(/\/+$/, '')}${apiPath('parish', 'Session', 'SignOut')}`, { method: 'POST', keepalive: true, headers: { Authorization: `Bearer ${token}` } }).catch(() => undefined)
}

/**
 * Watches the session: when the user signs out, the old token is revoked on the server. A role or parish switch replaces the token and is not a sign-out; a session the server has
 * already ended has nothing left to revoke. Called once at start-up.
 */
export const revokeTokenOnSignOut = (): void => {
  useSession.subscribe((state, previous) => {
    if (previous.token && state.token === null && state.signedOut) revoke(previous.token)
  })
}
