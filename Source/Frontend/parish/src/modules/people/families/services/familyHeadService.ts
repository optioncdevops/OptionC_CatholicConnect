import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { FamilyHeadCandidate, FamilyHeadChangeInput, FamilyHeadHistory, FamilyHeadIssue, FamilyHeadIssueQuery } from '../types/Family.types'

const route = (action: string) => apiPath('parish', 'FamilyHead', action)

/**
 * The Head of Family (Parish API, `FamilyHeadController`, part of feature 5): the Change Head Of Family dialog, the head history of the Family History
 * page and the Head Of Family Report. The parish and the user come from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const familyHeadService = {
  candidates: async (familyId: number): Promise<ApiResult<FamilyHeadCandidate[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilyHeadCandidate[]>>(route('GetFamilyHeadCandidates'), { params: { familyId } })),

  history: async (familyId: number): Promise<ApiResult<FamilyHeadHistory[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilyHeadHistory[]>>(route('GetFamilyHeadHistory'), { params: { familyId } })),

  issues: async (query: FamilyHeadIssueQuery): Promise<ApiResult<PagedResult<FamilyHeadIssue>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FamilyHeadIssue>>>(route('GetFamilyHeadIssues'), { params: query })),

  change: async (input: FamilyHeadChangeInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('ChangeFamilyHead'), input)),
}
