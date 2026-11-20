import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { appConfig } from '@app/config/app.config'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { menuForRole, roleName } from '@app/components/layout/nav'
import type { MenuEntry, SessionRole, SessionUser, SignInAnswer } from '@app/types/session'

export interface LoginResult {
  token: string
  user: SessionUser
  roles: SessionRole[]
  menu: MenuEntry[]
}

/** The session the app keeps, from the answer of the API; the menu is the portal's static menu of the role (README 10.2). */
export const toLoginResult = (answer: SignInAnswer): LoginResult => ({
  token: answer.token,
  user: {
    id: String(answer.user.userId),
    name: `${answer.user.firstName} ${answer.user.lastName}`.trim(),
    email: answer.user.email,
    role: roleName(answer.user.role),
    roleId: answer.user.role,
    congregationId: answer.user.congregationId,
    congregationName: answer.user.congregationName,
    congregationType: answer.user.congregationType,
    provinceId: answer.user.provinceId,
    provinceName: answer.user.provinceName,
    houseId: answer.user.houseId,
    houseName: answer.user.houseName,
  },
  roles: [],
  menu: menuForRole(answer.user.role),
})

const authRoute = (action: string) => {
  // The one text written here is the developer note for an app whose API does not issue tokens yet; it is not an API message.
  if (!appConfig.authApi) throw new Error('Sign-in is not available yet: the backend of this app does not issue tokens.')
  return apiPath(appConfig.authApi, appConfig.authController, action)
}

/**
 * Sign-in of a congregation user (Diocese API, `CongregationAuthentication/SignIn`, the `Congregation` JWT scheme). A refused sign-in does not
 * sign the user out (`skipAuthRedirect`), so the form can show the API's message.
 */
export const authService = {
  login: async (email: string, password: string): Promise<ApiResult<LoginResult>> => {
    const result = unwrapEnvelope(await httpClient.post<ApiResponse<SignInAnswer>>(authRoute('SignIn'), { email, password }, { skipAuthRedirect: true }))
    return { ...result, data: toLoginResult(result.data) }
  },
}
