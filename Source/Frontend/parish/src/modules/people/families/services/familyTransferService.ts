import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { FamilyTransferHistory, FamilyTransferInput, TransferDestination } from '../types/Family.types'
import type { FamilyTransferDecisionInput, FamilyTransferDetail, FamilyTransferItemInput, FamilyTransferQuery, FamilyTransferRow, FamilyTransferUpdateInput } from '../types/FamilyTransfer.types'

const transferRoute = (action: string) => apiPath('parish', 'FamilyTransfer', action)
const historyRoute = (action: string) => apiPath('parish', 'FamilyTransferHistory', action)

/**
 * Family transfers of the Families page (phase 16 step E): the destination search and the transfer request of the Request Transfer dialog, and the Family
 * Transfers tab (since 2026-12-10, before its own page `/family-transfers`): the requests the parish sends or receives, paged, searched and sorted on the
 * server, the details, the correction and cancel of a returned request, and the decisions (approve, return, reject at the source; accept, return, reject at
 * the destination) (Parish API `FamilyTransferController`, feature 307 Family Transfers); the Transfer History of the Family History page
 * (`FamilyTransferHistoryController`, feature 5). A family moves only when the destination parish accepts the request. The parish and the user come from the
 * token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const familyTransferService = {
  list: async (query: FamilyTransferQuery): Promise<ApiResult<PagedResult<FamilyTransferRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FamilyTransferRow>>>(transferRoute('GetFamilyTransfers'), { params: query })),

  details: async (id: number): Promise<ApiResult<FamilyTransferDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilyTransferDetail>>(transferRoute('GetFamilyTransfer'), { params: { id } })),

  destinations: async (query: PageQuery): Promise<ApiResult<PagedResult<TransferDestination>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<TransferDestination>>>(transferRoute('GetFamilyTransferDestinations'), { params: query })),

  history: async (familyId: number): Promise<ApiResult<FamilyTransferHistory[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilyTransferHistory[]>>(historyRoute('GetFamilyTransferHistory'), { params: { familyId } })),

  request: async (input: FamilyTransferInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number | null>>(transferRoute('SaveFamilyTransfer'), input)),

  update: async (input: FamilyTransferUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(transferRoute('UpdateFamilyTransfer'), input)),

  cancel: async (input: FamilyTransferItemInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(transferRoute('CancelFamilyTransfer'), input)),

  approve: async (input: FamilyTransferDecisionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(transferRoute('ApproveFamilyTransfer'), input)),

  return: async (input: FamilyTransferDecisionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(transferRoute('ReturnFamilyTransfer'), input)),

  reject: async (input: FamilyTransferDecisionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(transferRoute('RejectFamilyTransfer'), input)),

  accept: async (input: FamilyTransferDecisionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(transferRoute('AcceptFamilyTransfer'), input)),
}
