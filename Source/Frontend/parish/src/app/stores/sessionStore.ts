import { create } from 'zustand'
import { persist } from 'zustand/middleware'
import type { MenuEntry, SessionRole, SessionUser } from '@app/types/session'
import { clearCfrSession } from '@app/utilities/cfrSession'
import { clearSessionNotice } from '@app/utilities/sessionNotice'

export type { SessionUser } from '@app/types/session'

interface SessionState {
  token: string | null
  user: SessionUser | null
  /** The roles the user can switch to (empty when the API sends none, for example in prototype mode). */
  roles: SessionRole[]
  /** The menu and rights sent by the API with the session; empty means the app shows its static menu with full access. */
  menu: MenuEntry[]
  /** The user chose to sign out in this window (not an expired session): the next sign-in then starts at the dashboard, never at the page the last user left. Kept in memory only. */
  signedOut: boolean
  login: (token: string, user: SessionUser, roles?: SessionRole[], menu?: MenuEntry[]) => void
  /** Ends the session of this browser. `expired` is for a session the server ended: the sign-in page then brings the user back to the page they were on. */
  logout: (reason?: 'expired') => void
}

/** The browser storage key of the session. */
const SESSION_KEY = 'cc-session'

/** The session keys the earlier version of the portals kept in the same browser; a sign-out leaves none of them behind. */
const LEGACY_SESSION_KEYS: readonly string[] = ['parishToken', 'parishUserDetail', 'parishUserMenuRights', 'parishMenuList']

/** Takes the session out of the browser storage; a browser that blocks storage has nothing to clear. */
const clearStoredSession = (): void => {
  try {
    for (const key of [SESSION_KEY, ...LEGACY_SESSION_KEYS]) globalThis.localStorage.removeItem(key)
  } catch {
    // Storage is blocked: nothing was stored.
  }
}

/** Whether the browser storage still holds a signed-in session (another window may have ended it). */
const hasStoredToken = (): boolean => {
  try {
    const stored = JSON.parse(globalThis.localStorage.getItem(SESSION_KEY) ?? 'null') as { state?: { token?: string | null } } | null
    return Boolean(stored?.state?.token)
  } catch {
    return false
  }
}

/**
 * Signed-in user, token, roles and menu (persisted in this browser). The backend validates the JWT and checks every right on the
 * server; the UI only mirrors them to hide what the user may not use. A sign-out removes the stored session, and every other open window of the app signs out with it.
 */
export const useSession = create<SessionState>()(
  persist(
    (set) => ({
      token: null,
      user: null,
      roles: [],
      menu: [],
      signedOut: false,
      login: (token, user, roles = [], menu = []) => { clearSessionNotice(); set({ token, user, roles, menu, signedOut: false }) },
      logout: (reason) => {
        clearCfrSession()
        clearSessionNotice()
        set({ token: null, user: null, roles: [], menu: [], signedOut: reason !== 'expired' })
        clearStoredSession()
      },
    }),
    { name: SESSION_KEY, partialize: ({ token, user, roles, menu }) => ({ token, user, roles, menu }) },
  ),
)

// A `storage` event comes only from another window: when that window signed out, this one signs out too (a key of null means the whole storage was cleared).
globalThis.addEventListener('storage', (event) => {
  if (event.key !== null && event.key !== SESSION_KEY) return
  const { token, logout } = useSession.getState()
  if (token && !hasStoredToken()) logout()
})
