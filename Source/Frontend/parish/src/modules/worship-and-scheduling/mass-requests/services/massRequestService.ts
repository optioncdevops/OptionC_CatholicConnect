import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  MassRequest,
  MassRequestApproveInput,
  MassRequestInput,
  MassRequestMember,
  MassRequestOptions,
  MassRequestQuery,
  MassRequestRejectInput,
  MassRequestRow,
  MassRequestUpdateInput,
} from '../types/MassRequest.types'

const route = (action: string) => apiPath('parish', 'MassRequest', action)

/**
 * Mass requests (Parish API, `MassRequestController`, feature 62): the list, one request, the form lists, the member picker, the add, the update, the delete
 * (both only while Requested) and the approval and rejection (staff only). The parish, the caller and the role are never sent: the API takes them from the
 * token, and narrows a parishioner of role 10 to the own requests. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const massRequestService = {
  list: async (query: MassRequestQuery): Promise<ApiResult<PagedResult<MassRequestRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MassRequestRow>>>(route('GetMassRequests'), { params: query })),

  get: async (id: number): Promise<ApiResult<MassRequest>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MassRequest>>(route('GetMassRequest'), { params: { id } })),

  options: async (): Promise<ApiResult<MassRequestOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MassRequestOptions>>(route('GetMassRequestOptions'))),

  searchMembers: async (query: PageQuery): Promise<ApiResult<PagedResult<MassRequestMember>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MassRequestMember>>>(route('SearchMassRequestMembers'), { params: query })),

  /** Answers the id of the new request. */
  create: async (input: MassRequestInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveMassRequest'), input)),

  update: async (input: MassRequestUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateMassRequest'), input)),

  approve: async (input: MassRequestApproveInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ApproveMassRequest'), input)),

  reject: async (input: MassRequestRejectInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('RejectMassRequest'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteMassRequest'), { params: { id } })),
}
