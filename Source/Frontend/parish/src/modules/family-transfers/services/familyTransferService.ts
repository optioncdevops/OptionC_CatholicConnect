import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  FamilyTransferDecisionInput, FamilyTransferDestination, FamilyTransferDetail, FamilyTransferItemInput, FamilyTransferQuery, FamilyTransferRow, FamilyTransferUpdateInput,
} from '../types/FamilyTransfer.types'

const route = (action: string) => apiPath('parish', 'FamilyTransfer', action)

/**
 * Family Transfers (Parish API, `FamilyTransferController`, feature 307, phase 16 step E): the requests the signed-in user's parish sends or receives, paged,
 * searched and sorted on the server; the details, the correction and cancel of a returned request, and the decisions (approve, return, reject at the source;
 * accept, return, reject at the destination). The parish and the user are never sent: the API takes them from the token. Every method returns an `ApiResult`
 * with the API's message (rule F-11).
 */
export const familyTransferService = {
  list: async (query: FamilyTransferQuery): Promise<ApiResult<PagedResult<FamilyTransferRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FamilyTransferRow>>>(route('GetFamilyTransfers'), { params: query })),

  details: async (id: number): Promise<ApiResult<FamilyTransferDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilyTransferDetail>>(route('GetFamilyTransfer'), { params: { id } })),

  destinations: async (query: PageQuery): Promise<ApiResult<PagedResult<FamilyTransferDestination>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FamilyTransferDestination>>>(route('GetFamilyTransferDestinations'), { params: query })),

  update: async (input: FamilyTransferUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateFamilyTransfer'), input)),

  cancel: async (input: FamilyTransferItemInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('CancelFamilyTransfer'), input)),

  approve: async (input: FamilyTransferDecisionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ApproveFamilyTransfer'), input)),

  return: async (input: FamilyTransferDecisionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ReturnFamilyTransfer'), input)),

  reject: async (input: FamilyTransferDecisionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('RejectFamilyTransfer'), input)),

  accept: async (input: FamilyTransferDecisionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('AcceptFamilyTransfer'), input)),
}
