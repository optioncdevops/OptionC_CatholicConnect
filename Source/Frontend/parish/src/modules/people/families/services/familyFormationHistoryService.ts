import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { FamilyFormationRecord } from '../types/Family.types'

const route = (action: string) => apiPath('parish', 'FamilyFormationHistory', action)

/**
 * The Family Formation History of the Family History page (Parish API `FamilyFormationHistoryController`, feature 5 Families, phase 16 step F): every
 * formation a family of the parish was a previous family or the new family of. The parish comes from the token. Every method returns an `ApiResult` with
 * the API's message (rule F-11).
 */
export const familyFormationHistoryService = {
  history: async (familyId: number): Promise<ApiResult<FamilyFormationRecord[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilyFormationRecord[]>>(route('GetFamilyFormationHistory'), { params: { familyId } })),
}
