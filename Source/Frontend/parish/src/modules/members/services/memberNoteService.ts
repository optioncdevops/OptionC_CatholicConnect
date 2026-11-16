import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { MemberNote, MemberNoteInput, MemberNoteUpdateInput } from '../types/Member.types'

const route = (action: string) => apiPath('parish', 'MemberNote', action)

/**
 * Member notes (Parish API, `MemberNoteController`, part of feature 6): the dated notes of the Notes card of the member form. The parish is
 * never sent: the API takes it from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const memberNoteService = {
  list: async (memberId: number): Promise<ApiResult<MemberNote[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MemberNote[]>>(route('GetNotes'), { params: { memberId } })),

  get: async (id: number): Promise<ApiResult<MemberNote>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MemberNote>>(route('GetNote'), { params: { id } })),

  /** The answer's data is the new id (201). */
  create: async (input: MemberNoteInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveNote'), input)),

  update: async (input: MemberNoteUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateNote'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteNote'), { params: { id } })),
}
