import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Ticket, TicketEventPick, TicketEventPickQuery, TicketInput, TicketPage, TicketQuery, TicketType } from '../types/Ticket.types'

const route = (action: string) => apiPath('event', 'Ticket', action)

/**
 * Tickets (Event API, `TicketController`): the tickets of one event of the signed-in user's parish. The event and the ticket ids travel in the
 * query string and a save is JSON; the parish, the user and the ticket code are never sent. The list is paged, sorted and searched on the
 * server (rule F-14). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const ticketService = {
  list: async (query: TicketQuery): Promise<ApiResult<TicketPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<TicketPage>>(route('GetTickets'), { params: query })),

  get: async (eventId: number, id: number): Promise<ApiResult<Ticket>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Ticket>>(route('GetTicketById'), { params: { eventId, id } })),

  /** The ticket types of the parish for the Ticket Type select. */
  types: async (): Promise<ApiResult<TicketType[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<TicketType[]>>(route('GetTicketTypes'))),

  /** Adds a ticket (201); the answer's data is the new ticket id. */
  create: async (eventId: number, input: TicketInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveTicket'), input, { params: { eventId } })),

  update: async (eventId: number, id: number, input: TicketInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateTicket'), input, { params: { eventId, id } })),

  /** Deletes a ticket; the API deletes its discounts with it. */
  remove: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteTicket'), { params: { eventId, id } })),

  /** Whether registration is open for the event (`Registration/GetRegistrationSettings`, read only): the page warns when tickets are added while it is off. */
  registrationOpen: async (eventId: number): Promise<ApiResult<{ isRegistrationEnabled: boolean }>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<{ isRegistrationEnabled: boolean }>>(apiPath('event', 'Registration', 'GetRegistrationSettings'), { params: { eventId } })),

  /** One page of the events of the parish for the event picker (`Event/GetEvents`). */
  events: async (query: TicketEventPickQuery): Promise<ApiResult<PagedResult<TicketEventPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<TicketEventPick>>>(apiPath('event', 'Event', 'GetEvents'), { params: query })),
}
