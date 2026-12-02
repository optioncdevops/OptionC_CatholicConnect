import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  ContactPick,
  ContactPickQuery,
  Coordinator,
  CoordinatorQuery,
  EventContactsInput,
  EventModuleFlags,
  EventDetail,
  EventGreetingsInput,
  EventInput,
  EventListSummaryRow,
  EventOptions,
  EventQuery,
  EventStatusInput,
} from '../types/Event.types'

const route = (action: string) => apiPath('event', 'Event', action)
const contactRoute = (action: string) => apiPath('event', 'Contact', action)

/**
 * Events (Event API, `EventController`): the events of the signed-in user's parish. The list is paged, sorted and searched on the server (rule
 * F-14); ids travel in the query string, a save is JSON. The parish and the user are never sent: the API takes them from the token. Every method
 * returns an `ApiResult` with the API's message (rule F-11).
 */
export const eventService = {
  list: async (query: EventQuery): Promise<ApiResult<PagedResult<EventListSummaryRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<EventListSummaryRow>>>(route('GetEvents'), { params: query })),

  get: async (id: number): Promise<ApiResult<EventDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventDetail>>(route('GetEventById'), { params: { id } })),

  /** Adds an event (201); the answer's data is the new event id. */
  create: async (input: EventInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveEvent'), input)),

  /** Changes an event; the id is in the query string. The API refuses a Completed event. */
  update: async (id: number, input: EventInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateEvent'), input, { params: { id } })),

  /** Deletes an event (a soft delete); the API refuses a Completed event and an event in use. */
  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteEvent'), { params: { id } })),

  /** Archives an event: it leaves the lists and is read only until it is restored. */
  archive: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ArchiveEvent'), null, { params: { id } })),

  /** Restores an archived event. */
  restore: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('RestoreEvent'), null, { params: { id } })),

  /** Copies an event with its setup into a new Planned event (201); the answer data is the new event id. */
  copy: async (id: number): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('CopyEvent'), null, { params: { id } })),

  /** Moves an event to another status of the parish; the one write a Completed event accepts. */
  setStatus: async (id: number, input: EventStatusInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateEventStatus'), input, { params: { id } })),

  setGreetings: async (id: number, input: EventGreetingsInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateGreetings'), input, { params: { id } })),

  /** The lists of the event form: locations, categories, event types, statuses and time zones. */
  options: async (): Promise<ApiResult<EventOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventOptions>>(route('GetEventOptions'))),

  /** One page of the users of the parish who may coordinate an event, searched by the start of the name. */
  coordinators: async (query: CoordinatorQuery): Promise<ApiResult<PagedResult<Coordinator>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<Coordinator>>>(route('GetCoordinators'), { params: query })),

  /** One page of the contacts of the Contact Directory for the picker of "Who To Contact", searched by the start of the name, company or e-mail. */
  contactPicks: async (query: ContactPickQuery): Promise<ApiResult<PagedResult<ContactPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ContactPick>>>(contactRoute('GetContacts'), { params: query })),

  /** The contacts chosen for an event. */
  eventContacts: async (eventId: number): Promise<ApiResult<ContactPick[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ContactPick[]>>(contactRoute('GetEventContactList'), { params: { eventId } })),

  /** Replaces the contacts chosen for an event; the participants see them on the public event page. */
  /** The nine module switches of an event (`EventSetting/GetEventSetting`). */
  modules: async (eventId: number): Promise<ApiResult<EventModuleFlags>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventModuleFlags>>(apiPath('event', 'EventSetting', 'GetEventSetting'), { params: { eventId } })),

  /** Saves the nine module switches of an event (`EventSetting/UpdateEventSetting`); the event id is in the query string. */
  saveModules: async (eventId: number, input: EventModuleFlags): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(apiPath('event', 'EventSetting', 'UpdateEventSetting'), input, { params: { eventId } })),

  saveEventContacts: async (input: EventContactsInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(contactRoute('SaveEventContacts'), input)),
}
