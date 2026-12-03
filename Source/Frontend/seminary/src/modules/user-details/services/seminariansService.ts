import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ChangeStatusInput, SeminarianDetail, SeminarianLookups, SeminarianQuery, SeminarianRow } from '../types/Seminarians.types'

const route = (action: string) => apiPath('seminary', 'Seminarian', action)

/** Seminarians (Seminary API, `SeminarianController`): the list, the profile, the lookups, a paper of the profile and Change Status. */
export const seminariansService = {
  list: async (query: SeminarianQuery): Promise<ApiResult<PagedResult<SeminarianRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SeminarianRow>>>(route('GetSeminarians'), { params: query })),
  get: async (id: number): Promise<ApiResult<SeminarianDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SeminarianDetail>>(route('GetSeminarian'), { params: { id } })),
  lookups: async (): Promise<ApiResult<SeminarianLookups>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SeminarianLookups>>(route('GetSeminarianLookups'))),
  /** The file of one paper; a refusal comes back as an error with the API's message. */
  document: async (id: number, documentId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetSeminarianDocument'), { params: { id, documentId }, responseType: 'blob' }),
  changeStatus: async (input: ChangeStatusInput): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<unknown>>(route('ChangeSeminarianStatus'), input)),
}
