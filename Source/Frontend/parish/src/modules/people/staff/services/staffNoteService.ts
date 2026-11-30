import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { StaffNote, StaffNoteInput, StaffNoteUpdateInput } from '../types/Staff.types'

const route = (action: string) => apiPath('parish', 'StaffNote', action)

/**
 * Staff notes (Parish API, `StaffNoteController`, part of feature 7): the dated notes of the Notes card of the staff form. The parish is
 * never sent: the API takes it from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const staffNoteService = {
  list: async (staffId: number): Promise<ApiResult<StaffNote[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StaffNote[]>>(route('GetNotes'), { params: { staffId } })),

  get: async (id: number): Promise<ApiResult<StaffNote>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StaffNote>>(route('GetNote'), { params: { id } })),

  /** The answer's data is the new id (201). */
  create: async (input: StaffNoteInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveNote'), input)),

  update: async (input: StaffNoteUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateNote'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteNote'), { params: { id } })),
}
