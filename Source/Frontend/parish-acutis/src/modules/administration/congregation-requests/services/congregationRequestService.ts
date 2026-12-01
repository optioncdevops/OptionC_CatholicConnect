import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { CongregationRequestApproval, CongregationRequestListQuery, CongregationRequestReview, CongregationRequestSummary, LinkCongregationOption } from '../types/CongregationRequest.types'

const route = (action: string) => apiPath('parishAcutis', 'CongregationRequest', action)

/** The number of congregations the Link To Existing picker shows for one search text. */
const LINK_OPTION_COUNT = 20

/**
 * The review of the dioceses' congregation requests (ParishAcutis API, `CongregationRequestController`, feature 11): the list is paged on
 * the server, an approval or rejection is a JSON body. The Link To Existing picker searches the master (`Congregation/GetCongregationOptions`,
 * feature 10). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const congregationRequestService = {
  list: async (query: CongregationRequestListQuery): Promise<ApiResult<PagedResult<CongregationRequestSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationRequestSummary>>>(route('GetRequests'), { params: query })),

  get: async (id: number): Promise<ApiResult<CongregationRequestReview>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationRequestReview>>(route('GetRequest'), { params: { id } })),

  /** Approves as a new congregation (`congregationId` null) or linked to an existing one of the same type. */
  approve: async (id: number, congregationId: number | null): Promise<ApiResult<CongregationRequestApproval>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<CongregationRequestApproval>>(route('ApproveRequest'), { id, congregationId })),

  reject: async (id: number, reviewNote: string): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('RejectRequest'), { id, reviewNote })),

  /** The active congregations of one type whose name or abbreviation starts with the search text (at most 20). */
  linkOptions: async (congregationType: number, search: string): Promise<ApiResult<LinkCongregationOption[]>> => {
    const result = unwrapEnvelope(await httpClient.get<ApiResponse<{ congregations: LinkCongregationOption[] }>>(apiPath('parishAcutis', 'Congregation', 'GetCongregationOptions'), { params: { congregationType, search: search || undefined, pageSize: LINK_OPTION_COUNT } }))
    return { ...result, data: result.data.congregations }
  },
}
