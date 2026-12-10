import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  HouseholdDetail, HouseholdFamilyChoice, HouseholdFamilyInput, HouseholdFamilyRemoveInput, HouseholdHeadCandidate, HouseholdHeadCandidateQuery,
  HouseholdHeadChangeInput, HouseholdInput, HouseholdOptions, HouseholdQuery, HouseholdRow, HouseholdStatusInput, HouseholdUpdateInput,
} from '../types/Household.types'

const route = (action: string) => apiPath('parish', 'Household', action)

/**
 * Households (Parish API, `HouseholdController`, feature 303, phase 16 step D): the households of the signed-in user's parish, their families and the
 * Head of Household. The lists are paged, searched and sorted on the server; the family ids of the head candidates travel as repeated `familyIds`.
 * The parish is never sent: the API takes it from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const householdService = {
  list: async (query: HouseholdQuery): Promise<ApiResult<PagedResult<HouseholdRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<HouseholdRow>>>(route('GetHouseholds'), { params: query })),

  get: async (id: number): Promise<ApiResult<HouseholdDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<HouseholdDetail>>(route('GetHousehold'), { params: { id } })),

  options: async (): Promise<ApiResult<HouseholdOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<HouseholdOptions>>(route('GetHouseholdOptions'))),

  familyChoices: async (query: PageQuery): Promise<ApiResult<PagedResult<HouseholdFamilyChoice>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<HouseholdFamilyChoice>>>(route('GetHouseholdFamilyChoices'), { params: query })),

  headCandidates: async (query: HouseholdHeadCandidateQuery): Promise<ApiResult<HouseholdHeadCandidate[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<HouseholdHeadCandidate[]>>(route('GetHouseholdHeadCandidates'), { params: query, paramsSerializer: { indexes: null } })),

  /** The answer's data is the new id. */
  create: async (input: HouseholdInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveHousehold'), input)),

  update: async (input: HouseholdUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateHousehold'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteHousehold'), { params: { id } })),

  associateFamily: async (input: HouseholdFamilyInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('AssociateHouseholdFamily'), input)),

  removeFamily: async (input: HouseholdFamilyRemoveInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('RemoveHouseholdFamily'), input)),

  changeHead: async (input: HouseholdHeadChangeInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('ChangeHouseholdHead'), input)),

  setStatus: async (input: HouseholdStatusInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetHouseholdStatus'), input)),
}
