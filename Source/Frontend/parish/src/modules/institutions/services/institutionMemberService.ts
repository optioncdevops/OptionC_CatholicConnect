import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { InstitutionMember, InstitutionMemberInput, InstitutionMemberUpdateInput, PersonOption, PersonSearchQuery } from '../types/Institution.types'

const route = (action: string) => apiPath('parish', 'InstitutionMember', action)

/**
 * Office bearers of the institutions (Parish API, `InstitutionMemberController`, feature 100) and their person picker. Ids travel in the query string; a
 * save is JSON. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const institutionMemberService = {
  list: async (institutionId: number): Promise<ApiResult<InstitutionMember[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionMember[]>>(route('GetInstitutionMembers'), { params: { institutionId } })),

  get: async (id: number): Promise<ApiResult<InstitutionMember>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionMember>>(route('GetInstitutionMember'), { params: { id } })),

  /** One page of the people of one type the parish may choose (members, religious men and women of the parish, pastors of the diocese). */
  searchPeople: async (query: PersonSearchQuery): Promise<ApiResult<PagedResult<PersonOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PersonOption>>>(route('SearchPeople'), { params: query })),

  /** Saves a new office bearer; the answer's data is the new id (201). */
  create: async (input: InstitutionMemberInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveInstitutionMember'), input)),

  update: async (input: InstitutionMemberUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateInstitutionMember'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteInstitutionMember'), { params: { id } })),
}
