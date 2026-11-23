import { create } from 'zustand'
import { persist } from 'zustand/middleware'

/** The signed-in participant as the pages show it. The id comes from the participant token the Event API issued; the browser never decides it. */
export interface ParticipantUser {
  id: string
  name: string
  email: string
  /** True when the participant verified the e-mail address with a code. */
  emailVerified: boolean
}

interface ParticipantSessionState {
  token: string | null
  user: ParticipantUser | null
  login: (token: string, user: ParticipantUser) => void
  /** Marks the e-mail address of the signed-in participant verified (after Verify Email). */
  markVerified: () => void
  logout: () => void
}

/**
 * The signed-in participant and the participant token (persisted in this browser, under its own key so it never mixes with the staff session of
 * this app). The Event API validates the token on every participant call and refuses it on every staff endpoint; the browser only mirrors who is
 * signed in.
 */
export const useParticipantSession = create<ParticipantSessionState>()(
  persist(
    (set) => ({
      token: null,
      user: null,
      login: (token, user) => { set({ token, user }) },
      markVerified: () => { set((state) => ({ user: state.user ? { ...state.user, emailVerified: true } : null })) },
      logout: () => { set({ token: null, user: null }) },
    }),
    { name: 'cc-participant-session' },
  ),
)
