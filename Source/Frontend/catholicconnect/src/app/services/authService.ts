import { env } from '@app/config/env'
import type { SessionUser } from '@app/stores/sessionStore'

export interface LoginResult {
  token: string
  user: SessionUser
}

/**
 * Sign-in. The backend validates JWTs but does not issue them yet (open item in `.claude/architecture/Platform/backend/SKILL.md`), so only the
 * prototype (`VITE_DATA_SOURCE=mock`) can sign in, with any email and a password of 8 characters or more. Replace the API branch
 * with the real token call when the backend decides how tokens are issued.
 */
export const authService = {
  login: async (email: string, password: string): Promise<LoginResult> => {
    if (!env.useMockApi) throw new Error('Sign-in is not available yet: the backend does not issue tokens.')
    await new Promise((resolve) => { globalThis.setTimeout(resolve, 400) })
    if (password.length < 8) throw new Error('The email or password is not correct.')
    const name = email.split('@')[0]?.replace(/[._]/g, ' ') ?? 'Demo User'
    return { token: 'mock-token', user: { id: 'u1', name: name.replace(/\b\w/g, (c) => c.toUpperCase()), email, role: 'Administrator' } }
  },
}
