import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { SacramentRequestDecisionInput, SacramentRequestInput, SacramentRequestKind, SacramentRequestQuery, SacramentRequestRow } from '../types/Registration.types'

const route = (action: string) => apiPath('parish', 'SacramentRequest', action)

/** The request action of each register: the API checks the right of that register (Read Only is enough) and, for a parishioner, the own family. */
const REQUEST_ACTION: Record<SacramentRequestKind, string> = {
  1: 'RequestBaptismEntry',
  2: 'RequestEucharistEntry',
  3: 'RequestConfirmationEntry',
  4: 'RequestMatrimonyEntry',
  5: 'RequestFuneralEntry',
}

/**
 * Register requests (Parish API, `SacramentRequestController`): a request for a certificate or a correction of a register entry, and the list, approval and
 * rejection of the requests on the Registrations screen (feature 3). The parish and the user are never sent: the API takes them from the token. Every method
 * returns an `ApiResult` with the API's message (rule F-11).
 */
export const sacramentRequestService = {
  list: async (query: SacramentRequestQuery): Promise<ApiResult<PagedResult<SacramentRequestRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SacramentRequestRow>>>(route('GetSacramentRequests'), { params: query })),

  /** Answers the id of the new request. */
  request: async (kind: SacramentRequestKind, input: SacramentRequestInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(REQUEST_ACTION[kind]), input)),

  approve: async (input: SacramentRequestDecisionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ApproveSacramentRequest'), input)),

  reject: async (input: SacramentRequestDecisionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('RejectSacramentRequest'), input)),
}
