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
  login: (token: string, user: SessionUser, roles?: SessionRole[], menu?: MenuEntry[]) => void
  logout: () => void
}

/**
 * Signed-in user, token, roles and menu (persisted in this browser). The backend validates the JWT and checks every right on the
 * server; the UI only mirrors them to hide what the user may not use.
 */
export const useSession = create<SessionState>()(
  persist(
    (set) => ({
      token: null,
      user: null,
      roles: [],
      menu: [],
      login: (token, user, roles = [], menu = []) => { clearSessionNotice(); set({ token, user, roles, menu }) },
      logout: () => { clearCfrSession(); clearSessionNotice(); set({ token: null, user: null, roles: [], menu: [] }) },
    }),
    { name: 'cc-session' },
  ),
)
