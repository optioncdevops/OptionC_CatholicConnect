import { create } from 'zustand'
import { persist } from 'zustand/middleware'
import type { SessionUser } from '@app/types/session'

export type { SessionUser } from '@app/types/session'

interface SessionState {
  token: string | null
  user: SessionUser | null
  login: (token: string, user: SessionUser) => void
  /** Marks the e-mail address of the signed-in participant verified (after Verify Email). */
  markVerified: () => void
  logout: () => void
}

/**
 * The signed-in participant and the participant token (persisted in this browser). The Event API validates the token on every participant
 * call and refuses it on every staff endpoint; the portal only mirrors who is signed in.
 */
export const useSession = create<SessionState>()(
  persist(
    (set) => ({
      token: null,
      user: null,
      login: (token, user) => { set({ token, user }) },
      markVerified: () => { set((state) => ({ user: state.user ? { ...state.user, emailVerified: true } : null })) },
      logout: () => { set({ token: null, user: null }) },
    }),
    { name: 'cc-portal-session' },
  ),
)
