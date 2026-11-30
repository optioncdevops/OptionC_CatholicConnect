import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  EventCreated, EventDateRange, EventDetail, EventImageCreated, EventInput, EventListQuery, EventPickerItem, EventSummary, EventUpdateInput,
} from '../types/Event.types'

const route = (action: string) => apiPath('donor', 'Event', action)

/**
 * The events of the signed-in Admin's organisation (Donor API, `EventController`, Admin only; the organisation is the token's). The list is
 * paged, sorted (`start`, `name`, `status`), searched and filtered on the server (rule F-14); ids travel in the query string of GET and
 * DELETE; a save is JSON with the whole item list; an image is a separate multipart upload. Every method returns an `ApiResult` with the
 * API's message (rule F-11), except `image`, which is the image file itself.
 */
export const eventService = {
  /** The default range of the list's Start Date filter (the earliest and latest event start date of the organisation). */
  dateRange: async (): Promise<ApiResult<EventDateRange>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventDateRange>>(route('GetDateRange'))),

  list: async (query: EventListQuery): Promise<ApiResult<PagedResult<EventSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<EventSummary>>>(route('GetList'), { params: query })),

  get: async (eventId: number): Promise<ApiResult<EventDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventDetail>>(route('GetById'), { params: { eventId } })),

  /** Adds an event with its items; the answer carries the new id. */
  create: async (input: EventInput): Promise<ApiResult<EventCreated>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<EventCreated>>(route('Create'), input)),

  /** Saves an event and its whole item list (a row with `itemId` updates, a row without adds, a missing item is removed). */
  update: async (input: EventUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('Update'), input)),

  remove: async (eventId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('Delete'), { params: { eventId } })),

  /** Adds an image to an event (multipart fields `eventId` and `file`; at most 5 per event). */
  uploadImage: async (eventId: number, file: File): Promise<ApiResult<EventImageCreated>> =>
    unwrapEnvelope(await httpClient.upload<ApiResponse<EventImageCreated>>(route('UploadImage'), toFormData({ eventId, file }))),

  removeImage: async (eventId: number, imageId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteImage'), { params: { eventId, imageId } })),

  /** An image of an event (it needs the bearer token, so an `<img src>` cannot fetch it). */
  image: async (eventId: number, imageId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetImage'), { params: { eventId, imageId }, responseType: 'blob', skipRetry: true }),

  /** The organisation's fund-raising events, by name, returned whole (the donation screens' picker; `includeDeleted` for the donation-list filter). */
  picker: async (includeDeleted = false): Promise<ApiResult<EventPickerItem[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventPickerItem[]>>(route('GetPicker'), { params: { includeDeleted } })),
}
