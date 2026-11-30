import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'

const route = (action: string) => apiPath('event', 'EventFile', action)

/**
 * Event files (Event API, `EventFileController`): the cover images and the organizer logo of an event. An upload is multipart; ids travel in the
 * query string. The images need the bearer token, so they are fetched as blobs (an `<img src>` could not send it). Every method returns an
 * `ApiResult` with the API's message (rule F-11), except `image` and `logo`, which are the image files themselves.
 */
export const eventFileService = {
  /** Uploads 1 to 10 cover images (PNG, JPEG or GIF, at most 2 MB each) in one request, the part name is `files`. */
  uploadImages: async (eventId: number, files: File[]): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('UploadEventImages'), toFormData({ files }), { params: { eventId } })),

  removeImage: async (eventId: number, imageId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteEventImage'), { params: { eventId, imageId } })),

  /** A cover image as an image file; an image of another parish's event is a 404. */
  image: async (eventId: number, imageId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetEventImage'), { params: { eventId, imageId }, responseType: 'blob' }),

  /** Uploads the organizer logo (PNG, JPEG or GIF, at most 1 MB, replaces the stored one), the part name is `file`. */
  uploadLogo: async (eventId: number, file: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('UploadOrganizerLogo'), toFormData({ file }), { params: { eventId } })),

  /** The organizer logo as an image file. */
  logo: async (eventId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetOrganizerLogo'), { params: { eventId }, responseType: 'blob' }),
}
