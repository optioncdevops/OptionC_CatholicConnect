import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { SacramentApplicationQuery, SacramentApplicationRow, SacramentRequestDecisionInput } from '../types/Registration.types'

const route = (action: string) => apiPath('parish', 'SacramentApplication', action)

/**
 * Sacrament applications of the Heads of Family (Parish API, `SacramentApplicationController`, the right of New Registrations, feature 3; script 877): the
 * list of the parish's applications, and the approval and rejection on the Sacrament Applications tab. The decision body is the same as a register request's
 * (`id`, `note`). The parish and the user are never sent: the API takes them from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const sacramentApplicationService = {
  list: async (query: SacramentApplicationQuery): Promise<ApiResult<PagedResult<SacramentApplicationRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SacramentApplicationRow>>>(route('GetSacramentApplications'), { params: query })),

  approve: async (input: SacramentRequestDecisionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ApproveSacramentApplication'), input)),

  reject: async (input: SacramentRequestDecisionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('RejectSacramentApplication'), input)),
}
