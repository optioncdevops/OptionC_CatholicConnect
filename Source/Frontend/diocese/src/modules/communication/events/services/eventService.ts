import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  EventCalendarQuery, EventConvertToNewsInput, EventDetail, EventInput, EventNewsOptions, EventOccurrence, EventOptions, EventQuery, EventRow, EventSupportDataInput, EventUpdateInput,
} from '../types/Event.types'

const route = (action: string) => apiPath('diocese', 'ChurchEvent', action)
const newsRoute = (action: string) => apiPath('diocese', 'News', action)
const supportDataRoute = (action: string) => apiPath('diocese', 'SupportData', action)

/**
 * Events (Diocese API, `ChurchEventController`, the shared DPCommon service; menu feature Events, a top-level item after News): the diocese events of the signed-in
 * user's diocese (visibility applied on the server), paged on the server, and their occurrences for the month view. A save is JSON; the banner, the gallery images and
 * the flyer are sent one by one as multipart after the first save and read back through the API as files (never a bare URL).
 */
export const eventService = {
  list: async (query: EventQuery): Promise<ApiResult<PagedResult<EventRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<EventRow>>>(route('GetEventList'), { params: query })),

  get: async (id: number): Promise<ApiResult<EventDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventDetail>>(route('GetEventById'), { params: { id } })),

  /** The categories, the roles and the live main parishes of the diocese the form may choose. */
  options: async (): Promise<ApiResult<EventOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventOptions>>(route('GetEventOptions'))),

  /** The occurrences between two days (at most 62), one row per occurrence; allowed with a read right on Events or on Diocese Calendar. */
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

  /** Sends one gallery image (`kind` 1) or the flyer (`kind` 2, replacing the previous one); the answer's data is the new file id (201). */
  uploadFile: async (eventId: number, kind: number, file: File): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('UploadFile'), toFormData({ eventId, kind, file }))),

  removeFile: async (eventId: number, fileId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteFile'), { params: { eventId, fileId } })),

  /** The news categories a converted event may get (`News/GetNewsOptions`, read with the News right). */
  newsOptions: async (): Promise<ApiResult<EventNewsOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventNewsOptions>>(newsRoute('GetNewsOptions'))),

  /** Adds a row to a support list of the diocese (`SupportData/SaveSupportData`, the Data Acquisition right): an event or a news category; the answer's data is the new id. */
  createSupportData: async (input: EventSupportDataInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(supportDataRoute('SaveSupportData'), input)),

  /** Converts a finished, published event into a draft news item (`News/ConvertEventToNews`); the answer's data is the news id (201); a 409 carries the id of the news item made from the event earlier. */
  convertToNews: async (input: EventConvertToNewsInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(newsRoute('ConvertEventToNews'), input)),
}
