import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { FamilyTransferHistory, FamilyTransferInput, TransferTarget } from '../types/Family.types'

const route = (action: string) => apiPath('parish', 'FamilyTransfer', action)

/**
 * Family transfers (Parish API, `FamilyTransferController`, part of feature 5): the Transfer Family dialog and the Family History page. The
 * diocese and the current parish come from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const familyTransferService = {
  targets: async (): Promise<ApiResult<TransferTarget[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<TransferTarget[]>>(route('GetTransferOptions'))),

  history: async (familyId: number): Promise<ApiResult<FamilyTransferHistory[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilyTransferHistory[]>>(route('GetFamilyHistory'), { params: { familyId } })),

  transfer: async (input: FamilyTransferInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('TransferFamily'), input)),
}
