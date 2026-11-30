import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { EventPhotoPage, EventPhotoQuery, PhotoEventPick, PhotoEventPickQuery } from '../types/PhotoGallery.types'

const route = (action: string) => apiPath('event', 'PhotoGallery', action)

/**
 * Photo gallery (Event API, `PhotoGalleryController`): the photos of one event of the signed-in user's parish. The event and the photo ids
 * travel in the query string, an upload is multipart (1 to 10 parts named `files`); the parish and the user are never sent. The list is paged on
 * the server (rule F-14). Every method returns an `ApiResult` with the API's message (rule F-11), except `photo`, the image itself.
 */
export const photoGalleryService = {
  list: async (query: EventPhotoQuery): Promise<ApiResult<EventPhotoPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventPhotoPage>>(route('GetPhotos'), { params: query })),

  /** A photo as an image file (it needs the bearer token, so it is fetched as a blob); there are no thumbnails. */
  photo: async (eventId: number, id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetPhoto'), { params: { eventId, id }, responseType: 'blob' }),

  /** Uploads 1 to 10 photos (PNG or JPEG, at most 5 MB each, at most 9 MB together) in one request (201); the answer's data is the new photo ids. */
  upload: async (eventId: number, files: File[]): Promise<ApiResult<number[]>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number[]>>(route('UploadPhotos'), toFormData({ files }), { params: { eventId } })),

  /** Deletes a photo and its file. */
  remove: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeletePhoto'), { params: { eventId, id } })),

  /** One page of the events of the parish for the event picker (`Event/GetEvents`). */
  events: async (query: PhotoEventPickQuery): Promise<ApiResult<PagedResult<PhotoEventPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PhotoEventPick>>>(apiPath('event', 'Event', 'GetEvents'), { params: query })),
}
