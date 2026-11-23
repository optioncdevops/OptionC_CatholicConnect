import { create } from 'zustand'
import { persist } from 'zustand/middleware'

/** The dialogs the dashboard opens at most once per sign-in session. */
export type DashboardNotice = 'failedDonations' | 'wishlist' | 'accessPermission'

interface DashboardNoticeState {
  /** For each dialog, the key of the session it was already shown (or found empty) in; `null` when not yet. */
  shown: Record<DashboardNotice, string | null>
  /** Records that the dialog was handled in the session of `token` (only its key is kept). */
  markShown: (notice: DashboardNotice, token: string) => void
}

/** A short, non-secret key of a session token (a 32-bit string hash), so the token itself is never stored twice. */
export const noticeKey = (token: string): string => {
  let hash = 5381
  for (let index = 0; index < token.length; index += 1) hash = ((hash * 33) ^ token.charCodeAt(index)) >>> 0
  return `${String(token.length)}-${hash.toString(36)}`
}

/**
 * The once-per-session flags of the dashboard dialogs (legacy: once per session after the sign-in, kept in the server session). Persisted in this
 * browser beside the session (`cc-session`), so a page reload does not show them again, and keyed by a key of the session token: a new sign-in
 * (a new token) shows the dialogs again. Nothing secret is kept.
 */
export const useDashboardNotices = create<DashboardNoticeState>()(
  persist(
    (set) => ({
      shown: { failedDonations: null, wishlist: null, accessPermission: null },
      markShown: (notice, token) => { set((state) => ({ shown: { ...state.shown, [notice]: noticeKey(token) } })) },
    }),
    { name: 'cc-dashboard-notices', partialize: (state) => ({ shown: state.shown }) },
  ),
)
