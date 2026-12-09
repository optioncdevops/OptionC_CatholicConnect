import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { FamilyTransferHistory, FamilyTransferInput, TransferDestination } from '../types/Family.types'

const transferRoute = (action: string) => apiPath('parish', 'FamilyTransfer', action)
const historyRoute = (action: string) => apiPath('parish', 'FamilyTransferHistory', action)

/**
 * Family transfers of the Families page (phase 16 step E): the destination search and the transfer request of the Request Transfer dialog (Parish API
 * `FamilyTransferController`, feature 307 Family Transfers) and the Transfer History of the Family History page (`FamilyTransferHistoryController`,
 * feature 5). A family moves only when the destination parish accepts the request on the Family Transfers page. The parish comes from the token. Every
 * method returns an `ApiResult` with the API's message (rule F-11).
 */
export const familyTransferService = {
  destinations: async (query: PageQuery): Promise<ApiResult<PagedResult<TransferDestination>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<TransferDestination>>>(transferRoute('GetFamilyTransferDestinations'), { params: query })),

  history: async (familyId: number): Promise<ApiResult<FamilyTransferHistory[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilyTransferHistory[]>>(historyRoute('GetFamilyTransferHistory'), { params: { familyId } })),

  request: async (input: FamilyTransferInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number | null>>(transferRoute('SaveFamilyTransfer'), input)),
}
