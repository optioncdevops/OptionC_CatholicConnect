import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { MemberDetail, MemberInput, MemberOptions, MemberQuery, MemberRow, MemberSupportDataInput, MemberUpdateInput } from '../types/Member.types'

const route = (action: string) => apiPath('parish', 'Member', action)

/**
 * Members (Parish API, `MemberController`, feature 6): the members of the signed-in user's parish with their photo and sign-in access. The list
 * is paged, searched and sorted on the server; ids travel in the query string; a save is a multipart form (the photo as a file part). The parish
 * is never sent: the API takes it from the token. Every method returns an `ApiResult` with the API's message (rule F-11), except `photo`, which
 * is the image file itself.
 */
export const memberService = {
  list: async (query: MemberQuery): Promise<ApiResult<PagedResult<MemberRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MemberRow>>>(route('GetMembers'), { params: query })),

  get: async (id: number): Promise<ApiResult<MemberDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MemberDetail>>(route('GetMember'), { params: { id } })),

  options: async (): Promise<ApiResult<MemberOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MemberOptions>>(route('GetMemberOptions'))),

  /** Adds a study level, program or occupation from a + of the form (`SupportData/SaveSupportData`, Data Acquisition write right); answers the new id. */
  createSupportData: async (input: MemberSupportDataInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(apiPath('parish', 'SupportData', 'SaveSupportData'), input)),

  /** The photo as an image (it needs the bearer token, so an `<img src>` cannot fetch it); a member without a photo is a 404. */
  photo: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetMemberPhoto'), { params: { id }, responseType: 'blob' }),

  /** Saves the member as a multipart form (the photo as a file part); the answer's data is the new id (201). */
  create: async (input: MemberInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveMember'), toFormData({ ...input }))),

  /** Saves the member as a multipart form (a new photo as a file part, or the removal switch). */
  update: async (input: MemberUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateMember'), toFormData({ ...input }))),

  archive: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ArchiveMember'), null, { params: { id } })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteMember'), { params: { id } })),
}
