import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  EventCalendarQuery, EventConvertToNewsInput, EventDetail, EventInput, EventNewsOptions, EventOccurrence, EventOptions, EventQuery, EventRow, EventUpdateInput,
} from '../types/Event.types'

const route = (action: string) => apiPath('parish', 'ChurchEvent', action)
const newsRoute = (action: string) => apiPath('parish', 'News', action)

/**
 * Events (Parish API, `ChurchEventController`, the shared DPCommon service; menu feature Events under Communication 17): the parish's own events and the diocese
 * events aimed at the parish and the user's role (visibility applied on the server), paged on the server, and the occurrences of a date range for the month view.
 * A save is JSON; the banner, the gallery images and the flyer are sent one by one as multipart after the first save and read back through the API as files.
 */
export const eventService = {
  list: async (query: EventQuery): Promise<ApiResult<PagedResult<EventRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<EventRow>>>(route('GetEventList'), { params: query })),

  get: async (id: number): Promise<ApiResult<EventDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventDetail>>(route('GetEventById'), { params: { id } })),

  /** The categories and the roles the parish may choose (the parishes are empty in the Parish portal). */
  options: async (): Promise<ApiResult<EventOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventOptions>>(route('GetEventOptions'))),

  /** The occurrences of the published events inside a range of at most 62 days. */
  calendar: async (query: EventCalendarQuery): Promise<ApiResult<EventOccurrence[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventOccurrence[]>>(route('GetEventCalendar'), { params: query })),

  /** Adds an event; the answer's data is the new id (201). */
  create: async (input: EventInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveEvent'), input)),

  update: async (input: EventUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateEvent'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteEvent'), { params: { id } })),

  /** The banner image as a file. */
  banner: async (eventId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetBanner'), { params: { eventId }, responseType: 'blob' }),

  /** Sends (or replaces) the banner image. */
  uploadBanner: async (eventId: number, file: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('UploadBanner'), toFormData({ eventId, file }))),

  removeBanner: async (eventId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('RemoveBanner'), { params: { eventId } })),

  /** A gallery image or the flyer as a file. */
  file: async (eventId: number, fileId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetFile'), { params: { eventId, fileId }, responseType: 'blob' }),

  /** Sends one gallery image (`kind` 1) or the flyer (`kind` 2, replacing the stored one); the answer's data is the new file id (201). */
  uploadFile: async (eventId: number, kind: number, file: File): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('UploadFile'), toFormData({ eventId, kind, file }))),

  removeFile: async (eventId: number, fileId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteFile'), { params: { eventId, fileId } })),

  /** The news categories a converted event may get (`News/GetNewsOptions`, read with the News right). */
  newsOptions: async (): Promise<ApiResult<EventNewsOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventNewsOptions>>(newsRoute('GetNewsOptions'))),

  /** Converts a finished, published event into a draft news item (`News/ConvertEventToNews`); the answer's data is the news id (201); a 409 carries the id of the news item made from the event earlier. */
  convertToNews: async (input: EventConvertToNewsInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(newsRoute('ConvertEventToNews'), input)),
}
