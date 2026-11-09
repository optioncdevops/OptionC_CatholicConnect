import { unwrapEnvelope, type ApiResult } from '@app/api/unwrapEnvelope'
import { env } from '@app/config/env'
import type { SessionUser } from '@app/stores/sessionStore'
import { mockLogin } from '@mocks/auth'

export interface LoginResult {
  token: string
  user: SessionUser
}

/**
 * Sign-in. The backend validates JWTs but does not issue them yet (open item in `.claude/architecture/Platform/backend/SKILL.md`), so only the
 * prototype (`VITE_DATA_SOURCE=mock`, `src/mocks/auth.ts`) can sign in. Replace the API branch with the real token call when the backend
 * decides how tokens are issued. The one text written here is the developer note for that gap, the only message not taken from an API answer.
 */
export const authService = {
  login: async (email: string, password: string): Promise<ApiResult<LoginResult>> => {
    if (!env.useMockApi) throw new Error('Sign-in is not available yet: the backend does not issue tokens.')
    return unwrapEnvelope(await mockLogin(email, password))
  },
}
