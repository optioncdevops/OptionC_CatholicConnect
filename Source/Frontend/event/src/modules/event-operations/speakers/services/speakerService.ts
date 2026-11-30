import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  ExistingUser,
  ExistingUserQuery,
  Speaker,
  SpeakerEventPick,
  SpeakerEventPickQuery,
  SpeakerInput,
  SpeakerPage,
  SpeakerQuery,
} from '../types/Speaker.types'

const route = (action: string) => apiPath('event', 'Speaker', action)

/**
 * Speakers (Event API, `SpeakerController`): the speakers of one event of the signed-in user's parish. The event and the speaker ids travel in
 * the query string, a save is JSON, a logo is multipart (part `file`); the parish and the user are never sent. The list is paged, sorted and
 * searched on the server (rule F-14). Every method returns an `ApiResult` with the API's message (rule F-11), except `logo`, the image itself.
 */
export const speakerService = {
  list: async (query: SpeakerQuery): Promise<ApiResult<SpeakerPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SpeakerPage>>(route('GetSpeakers'), { params: query })),

  get: async (eventId: number, id: number): Promise<ApiResult<Speaker>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Speaker>>(route('GetSpeakerById'), { params: { eventId, id } })),

  /** One page of the active users of the parish for the "Existing User" picker, each flagged when already a speaker of the event. */
  existingUsers: async (query: ExistingUserQuery): Promise<ApiResult<PagedResult<ExistingUser>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ExistingUser>>>(route('GetExistingUsers'), { params: query })),

  /** Adds a speaker (201); the answer's data is the new speaker id. */
  create: async (eventId: number, input: SpeakerInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveSpeaker'), input, { params: { eventId } })),

  update: async (eventId: number, id: number, input: SpeakerInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateSpeaker'), input, { params: { eventId, id } })),

  remove: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteSpeaker'), { params: { eventId, id } })),

  /** Uploads the logo of a speaker (PNG or JPEG, at most 1 MB; it replaces the stored one), the part name is `file`. */
  uploadLogo: async (eventId: number, id: number, file: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('UploadSpeakerLogo'), toFormData({ file }), { params: { eventId, id } })),

  /** Removes the logo of a speaker (the "Remove" link). */
  removeLogo: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteSpeakerLogo'), { params: { eventId, id } })),

  /** The logo of a speaker as an image file (it needs the bearer token, so it is fetched as a blob). */
  logo: async (eventId: number, id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetSpeakerLogo'), { params: { eventId, id }, responseType: 'blob' }),

  /** One page of the events of the parish for the event picker (`Event/GetEvents`). */
  events: async (query: SpeakerEventPickQuery): Promise<ApiResult<PagedResult<SpeakerEventPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SpeakerEventPick>>>(apiPath('event', 'Event', 'GetEvents'), { params: query })),
}
