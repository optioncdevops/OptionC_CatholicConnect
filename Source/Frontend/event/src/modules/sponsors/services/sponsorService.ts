import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { Sponsor, SponsorEventPick, SponsorEventPickQuery, SponsorInput, SponsorPage, SponsorQuery } from '../types/Sponsor.types'

const route = (action: string) => apiPath('event', 'Sponsor', action)

/**
 * Sponsors (Event API, `SponsorController`): the sponsors of one event of the signed-in user's parish. The event and the sponsor ids travel in
 * the query string, a save is JSON, a logo is multipart (part `file`); the parish and the user are never sent. The list is paged, sorted and
 * searched on the server (rule F-14). Every method returns an `ApiResult` with the API's message (rule F-11), except `logo`, the image itself.
 */
export const sponsorService = {
  list: async (query: SponsorQuery): Promise<ApiResult<SponsorPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SponsorPage>>(route('GetSponsors'), { params: query })),

  get: async (eventId: number, id: number): Promise<ApiResult<Sponsor>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Sponsor>>(route('GetSponsorById'), { params: { eventId, id } })),

  /** Adds a sponsor (201); the answer's data is the new sponsor id. */
  create: async (eventId: number, input: SponsorInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveSponsor'), input, { params: { eventId } })),

  update: async (eventId: number, id: number, input: SponsorInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateSponsor'), input, { params: { eventId, id } })),

  remove: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteSponsor'), { params: { eventId, id } })),

  /** Uploads the logo of a sponsor (PNG or JPEG, at most 1 MB; it replaces the stored one), the part name is `file`. */
  uploadLogo: async (eventId: number, id: number, file: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('UploadSponsorLogo'), toFormData({ file }), { params: { eventId, id } })),

  /** Removes the logo of a sponsor (the "Remove" link). */
  removeLogo: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteSponsorLogo'), { params: { eventId, id } })),

  /** The logo of a sponsor as an image file (it needs the bearer token, so it is fetched as a blob). */
  logo: async (eventId: number, id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetSponsorLogo'), { params: { eventId, id }, responseType: 'blob' }),

  /** One page of the events of the parish for the event picker (`Event/GetEvents`). */
  events: async (query: SponsorEventPickQuery): Promise<ApiResult<PagedResult<SponsorEventPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SponsorEventPick>>>(apiPath('event', 'Event', 'GetEvents'), { params: query })),
}
