import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { SeminaryChoice, SignInAnswer } from '../types/PortalShell.types'

const route = (action: string) => apiPath('seminary', 'Authentication', action)

/** The frame of the portal (Seminary API, `AuthenticationController`): the person's seminaries and the seminary switch. Each returns an `ApiResult` (rule F-2). */
export const portalShellService = {
  mySeminaries: async (): Promise<ApiResult<SeminaryChoice[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SeminaryChoice[]>>(route('GetMySeminaries'))),

  chooseSeminary: async (seminaryId: number): Promise<ApiResult<SignInAnswer>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<SignInAnswer>>(route('ChooseSeminary'), { seminaryId })),
}
