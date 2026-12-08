import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Seminary, SeminaryCreateInput, SeminaryInput, SeminaryListQuery, SeminaryOptions, SeminarySummary, SeminaryTransferInput } from '../types/Seminary.types'

const route = (action: string) => apiPath('parishAcutis', 'Seminary', action)

/**
 * The seminary master of the Acutis portal (ParishAcutis API, `SeminaryController`, feature 17): the list is paged, sorted and searched on
 * the server (rule F-14), a save is a JSON body. A seminary is activated or deactivated, never deleted, and changes owner through a
 * transfer. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const seminaryService = {
  list: async (query: SeminaryListQuery): Promise<ApiResult<PagedResult<SeminarySummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SeminarySummary>>>(route('GetSeminaries'), { params: query })),

  get: async (id: number): Promise<ApiResult<Seminary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Seminary>>(route('GetSeminary'), { params: { id } })),

  /** The dioceses, congregations, provinces, states and countries of the form and of the transfer dialog. */
  options: async (): Promise<ApiResult<SeminaryOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SeminaryOptions>>(route('GetSeminaryOptions'))),

  /** Adds a seminary with its owner and its first Seminary Portal Administrator; the answer's data is the new id. */
  create: async (input: SeminaryCreateInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveSeminary'), input)),

  update: async (id: number, input: SeminaryInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateSeminary'), { ...input, id })),

  /** Activates or deactivates a seminary. */
  setStatus: async (id: number, isActive: boolean): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetSeminaryStatus'), { id, isActive })),

  /** Moves a seminary to another diocese or congregation, with the reason and the effective date kept in its history. */
  transfer: async (input: SeminaryTransferInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('TransferSeminaryOwnership'), input)),
}
