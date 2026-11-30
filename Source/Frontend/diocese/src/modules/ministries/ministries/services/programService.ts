import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Program, ProgramInput, ProgramSummary } from '../types/Program.types'

const route = (action: string) => apiPath('diocese', 'Program', action)

/**
 * The programs of the signed-in user's diocese (Diocese API, `ProgramController`): the list is paged, sorted and searched on the server (rule F-14), ids travel in the query string.
 * The diocese is never sent: the API takes it from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const programService = {
  list: async (query: PageQuery): Promise<ApiResult<PagedResult<ProgramSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ProgramSummary>>>(route('GetPrograms'), { params: query })),

  get: async (id: number): Promise<ApiResult<Program>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Program>>(route('GetProgram'), { params: { id } })),

  /** Adds a program; the answer's data is the new id. */
  create: async (input: ProgramInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveProgram'), input)),

  update: async (id: number, input: ProgramInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateProgram'), { ...input, id })),

  /** Deletes a program; one that has activities is refused by the server (409). */
  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteProgram'), { params: { id } })),
}
