import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  ReligiousKind, ReligiousPersonDetail, ReligiousPersonInput, ReligiousPersonOptions, ReligiousPersonQuery, ReligiousPersonRow, ReligiousPersonUpdateInput,
} from '../types/ReligiousPerson.types'
import { RELIGIOUS_API_SERVICE } from '../utils/religiousPortal'
import { RELIGIOUS_KINDS } from '../utils/religiousPersonUtils'

const route = (kind: ReligiousKind, action: string) => apiPath(RELIGIOUS_API_SERVICE, RELIGIOUS_KINDS[kind].controller, action)

/**
 * Religious men, religious women and seminarians (`ReligiousMenController`, `ReligiousWomenController`, `SeminariansController`, the shared DPCommon service):
 * one controller per page, so the right is the page's feature. The list is paged, searched and sorted on the server; ids travel in the query string; a save is
 * JSON (the education and formation grids are lists) and the photo has its own upload and removal. Every method returns an `ApiResult` with the API's message
 * (rule F-11), except `photo`, which is the image file itself.
 */
export const religiousPersonService = {
  list: async (kind: ReligiousKind, query: ReligiousPersonQuery): Promise<ApiResult<PagedResult<ReligiousPersonRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ReligiousPersonRow>>>(route(kind, 'GetPeople'), { params: query })),

  get: async (kind: ReligiousKind, id: number): Promise<ApiResult<ReligiousPersonDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReligiousPersonDetail>>(route(kind, 'GetPerson'), { params: { id } })),

  options: async (kind: ReligiousKind): Promise<ApiResult<ReligiousPersonOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReligiousPersonOptions>>(route(kind, 'GetPersonOptions'))),

  /** The photo as an image (it needs the bearer token, so an `<img src>` cannot fetch it); a person without a photo is a 404. */
  photo: async (kind: ReligiousKind, id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route(kind, 'GetPhoto'), { params: { id }, responseType: 'blob' }),

  /** Saves a new person; the answer's data is the new id (201). */
  create: async (kind: ReligiousKind, input: ReligiousPersonInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind, 'SavePerson'), input)),

  update: async (kind: ReligiousKind, input: ReligiousPersonUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind, 'UpdatePerson'), input)),

  /** Stores the photo (multipart: the id and the file), replacing the previous one. */
  uploadPhoto: async (kind: ReligiousKind, id: number, photo: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route(kind, 'UploadPhoto'), toFormData({ id, photo }))),

  removePhoto: async (kind: ReligiousKind, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind, 'RemovePhoto'), { params: { id } })),

  remove: async (kind: ReligiousKind, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind, 'DeletePerson'), { params: { id } })),
}
