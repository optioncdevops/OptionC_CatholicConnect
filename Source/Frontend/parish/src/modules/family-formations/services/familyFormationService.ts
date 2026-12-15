import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  FamilyFormationApprovalInput, FamilyFormationCandidate, FamilyFormationDetail, FamilyFormationHousehold, FamilyFormationInput, FamilyFormationItemInput, FamilyFormationOptions,
  FamilyFormationParish, FamilyFormationPartnerCandidateQuery, FamilyFormationQuery, FamilyFormationRejectInput, FamilyFormationRow,
} from '../types/FamilyFormation.types'

const route = (action: string) => apiPath('parish', 'FamilyFormation', action)

/**
 * Family Formations (Parish API, `FamilyFormationController`, feature 308, phase 16 step F): the requests awaiting the parish or involving it, paged, searched
 * and sorted on the server; the pickers (the parish's members, the other parish's members, a POST so only a role that may request reads them, the
 * parishes, the households), the form lists, the request, the cancel and the decisions. The parish and the user are never sent: the API takes them from the token. Every method returns an
 * `ApiResult` with the API's message (rule F-11).
 */
export const familyFormationService = {
  list: async (query: FamilyFormationQuery): Promise<ApiResult<PagedResult<FamilyFormationRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FamilyFormationRow>>>(route('GetFamilyFormations'), { params: query })),

  details: async (id: number): Promise<ApiResult<FamilyFormationDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilyFormationDetail>>(route('GetFamilyFormation'), { params: { id } })),

  candidates: async (query: PageQuery): Promise<ApiResult<PagedResult<FamilyFormationCandidate>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FamilyFormationCandidate>>>(route('GetFamilyFormationCandidates'), { params: query })),

  partnerCandidates: async (query: FamilyFormationPartnerCandidateQuery): Promise<ApiResult<PagedResult<FamilyFormationCandidate>>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<PagedResult<FamilyFormationCandidate>>>(route('FindFamilyFormationPartnerCandidates'), query)),

  parishes: async (query: PageQuery): Promise<ApiResult<PagedResult<FamilyFormationParish>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FamilyFormationParish>>>(route('GetFamilyFormationParishes'), { params: query })),

  households: async (query: PageQuery): Promise<ApiResult<PagedResult<FamilyFormationHousehold>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FamilyFormationHousehold>>>(route('GetFamilyFormationHouseholds'), { params: query })),

  options: async (): Promise<ApiResult<FamilyFormationOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilyFormationOptions>>(route('GetFamilyFormationOptions'))),

  create: async (input: FamilyFormationInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number | null>>(route('SaveFamilyFormation'), input)),

  cancel: async (input: FamilyFormationItemInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('CancelFamilyFormation'), input)),

  approve: async (input: FamilyFormationApprovalInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ApproveFamilyFormation'), input)),

  reject: async (input: FamilyFormationRejectInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('RejectFamilyFormation'), input)),
}
