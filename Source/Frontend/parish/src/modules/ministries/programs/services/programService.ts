import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Program, ProgramInput, ProgramQuery, ProgramRow, ProgramUpdateInput } from '../types/Program.types'

const route = (action: string) => apiPath('parish', 'ParishProgram', action)

/**
 * Programs (Parish API, `ParishProgramController`, feature 106): the programs of the signed-in user's parish. The list is paged, searched and sorted on the
 * server; ids travel in the query string; a save is JSON. The parish is never sent. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const programService = {
  list: async (query: ProgramQuery): Promise<ApiResult<PagedResult<ProgramRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ProgramRow>>>(route('GetPrograms'), { params: query })),

  get: async (id: number): Promise<ApiResult<Program>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Program>>(route('GetProgram'), { params: { id } })),

  /** Saves a new program; the answer's data is the new id (201). */
  create: async (input: ProgramInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveProgram'), input)),

  update: async (input: ProgramUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateProgram'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteProgram'), { params: { id } })),
}
