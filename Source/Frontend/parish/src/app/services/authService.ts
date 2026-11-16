import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { appConfig } from '@app/config/app.config'
import { apiPath } from '@app/config/apiRoutes'
import { env } from '@app/config/env'
import { httpClient } from '@app/config/httpClient'
import type { MenuEntry, SessionRole, SessionUser, SignInAnswer } from '@app/types/session'
import { mockLogin } from '@mocks/auth'

export interface LoginResult {
  token: string
  user: SessionUser
  roles: SessionRole[]
  menu: MenuEntry[]
}

/** The session the app keeps, from the answer of the API (`SignInResult`). */
export const toLoginResult = (answer: SignInAnswer): LoginResult => ({
  token: answer.token,
  user: {
    id: String(answer.user.userId),
    name: `${answer.user.firstName} ${answer.user.lastName}`.trim(),
    email: answer.user.email,
    role: answer.user.roleName,
    roleId: answer.user.roleId,
    dioceseId: answer.user.dioceseId,
    dioceseName: answer.user.dioceseName,
    parishId: answer.user.parishId,
    parishName: answer.user.parishName,
    organizationId: answer.user.organizationId,
    organizationName: answer.user.organizationName,
  },
  roles: answer.roles,
  menu: answer.menu,
})

const authRoute = (action: string) => {
  // The one text written here is the developer note for an app whose API does not issue tokens yet; it is not an API message.
  if (!appConfig.authApi) throw new Error('Sign-in is not available yet: the backend of this app does not issue tokens.')
  return apiPath(appConfig.authApi, 'Authentication', action)
}

/**
 * Sign-in and role switch. The API named by `appConfig.authApi` issues the token (the Diocese and Parish APIs do: `Authentication/SignIn`); an app
 * whose API does not issue tokens yet can only use the prototype (`VITE_DATA_SOURCE=mock`, `src/mocks/auth.ts`). A refused sign-in does not
 * sign the user out (`skipAuthRedirect`), so the form can show the API's message.
 */
export const authService = {
  login: async (email: string, password: string): Promise<ApiResult<LoginResult>> => {
    if (env.useMockApi) return unwrapEnvelope(await mockLogin(email, password))
    const result = unwrapEnvelope(await httpClient.post<ApiResponse<SignInAnswer>>(authRoute('SignIn'), { email, password }, { skipAuthRedirect: true }))
    return { ...result, data: toLoginResult(result.data) }
  },

  switchRole: async (roleId: number): Promise<ApiResult<LoginResult>> => {
    const result = unwrapEnvelope(await httpClient.post<ApiResponse<SignInAnswer>>(authRoute('SwitchRole'), { roleId }))
    return { ...result, data: toLoginResult(result.data) }
  },
}
