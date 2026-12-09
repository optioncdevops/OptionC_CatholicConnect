import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  InstitutionAdministrator,
  InstitutionDetail,
  InstitutionInput,
  InstitutionOptions,
  InstitutionOwnerFields,
  InstitutionParishLink,
  InstitutionQuery,
  InstitutionSimilar,
  InstitutionSummary,
} from '../types/Institution.types'

const route = (action: string) => apiPath('parish', 'Institution', action)
const parishRoute = (action: string) => apiPath('parish', 'InstitutionParish', action)

/**
 * The institution register as the signed-in user's parish sees it (Parish API, menu Institutions, feature 100, phase IN1; controllers `Institution` and `InstitutionParish`): the
 * institutions the parish or one of its missions owns, those located in it and those it supports. The diocese, the parish and the user come from the token; the server refuses a
 * change to an institution the parish does not own. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const institutionService = {
  list: async (query: InstitutionQuery): Promise<ApiResult<PagedResult<InstitutionSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<InstitutionSummary>>>(route('GetInstitutions'), { params: query })),

  get: async (id: number): Promise<ApiResult<InstitutionDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionDetail>>(route('GetInstitution'), { params: { id } })),

  options: async (): Promise<ApiResult<InstitutionOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionOptions>>(route('GetInstitutionOptions'))),

  similar: async (name: string, id: number | undefined): Promise<ApiResult<InstitutionSimilar[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionSimilar[]>>(route('GetSimilarInstitutions'), { params: { name, id } })),

  administrators: async (id: number): Promise<ApiResult<InstitutionAdministrator[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionAdministrator[]>>(route('GetInstitutionAdministrators'), { params: { id } })),

  create: async (input: InstitutionInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveInstitution'), input)),

  update: async (id: number, fields: InstitutionOwnerFields): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateInstitution'), { ...fields, id })),

  close: async (id: number, closedOn: string, closedReason: string | null): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('CloseInstitution'), { id, closedOn, closedReason })),

  reopen: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ReopenInstitution'), null, { params: { id } })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteInstitution'), { params: { id } })),

  supportingParishes: async (institutionId: number): Promise<ApiResult<InstitutionParishLink[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionParishLink[]>>(parishRoute('GetSupportingParishes'), { params: { institutionId } })),

  addSupportingParish: async (institutionId: number, parishId: number, startedOn: string, notes: string | null): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(parishRoute('SaveSupportingParish'), { institutionId, parishId, startedOn, notes })),

  endSupportingParish: async (id: number, endedOn: string): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(parishRoute('EndSupportingParish'), { id, endedOn })),

  removeSupportingParish: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(parishRoute('DeleteSupportingParish'), { params: { id } })),

}
