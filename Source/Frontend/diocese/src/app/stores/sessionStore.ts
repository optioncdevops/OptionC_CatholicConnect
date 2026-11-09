import { create } from 'zustand'
import { persist } from 'zustand/middleware'

export interface SessionUser {
  id: string
  name: string
  email: string
  role: string
}

interface SessionState {
  token: string | null
  user: SessionUser | null
  login: (token: string, user: SessionUser) => void
  logout: () => void
}

/** Signed-in user and token (persisted in this browser). The backend validates the JWT; the UI only mirrors it. */
export const useSession = create<SessionState>()(
  persist(
    (set) => ({
      token: null,
      user: null,
      login: (token, user) => { set({ token, user }) },
      logout: () => { set({ token: null, user: null }) },
    }),
    { name: 'cc-session' },
  ),
)
