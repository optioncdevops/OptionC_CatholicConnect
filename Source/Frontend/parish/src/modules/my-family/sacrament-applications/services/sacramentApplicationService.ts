import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { SacramentApplicationInput, SacramentApplicationOptions, SacramentApplicationQuery, SacramentApplicationRow } from '../types/SacramentApplication.types'

const route = (action: string) => apiPath('parish', 'MySacramentApplication', action)

/**
 * Sacrament Applications of the Member Portal (Parish API, `MySacramentApplicationController`, feature 312, script 902): the applications of the member's family
 * (paged, searched and filtered on the server), the New Application options and the application of the Head of Family. The member, the family and the parish are
 * never sent: the API takes them from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const sacramentApplicationService = {
  list: async (query: SacramentApplicationQuery): Promise<ApiResult<PagedResult<SacramentApplicationRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SacramentApplicationRow>>>(route('GetMySacramentApplications'), { params: query })),

  options: async (): Promise<ApiResult<SacramentApplicationOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SacramentApplicationOptions>>(route('GetMySacramentApplicationOptions'))),

  /** The answer's data is the new application id. */
  create: async (input: SacramentApplicationInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('AddMySacramentApplication'), input)),
}
