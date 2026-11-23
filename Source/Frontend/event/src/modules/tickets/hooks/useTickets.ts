import { keepPreviousData, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { ticketService } from '../services/ticketService'
import type { TicketEventPickQuery, TicketInput, TicketQuery } from '../types/Ticket.types'

/** Query keys of the tickets module: one place, so a mutation invalidates exactly what it changed. The list keys hold the whole query. */
export const ticketKeys = {
  lists: ['tickets', 'list'] as const,
  list: (query: TicketQuery) => ['tickets', 'list', query] as const,
  details: ['tickets', 'detail'] as const,
  detail: (eventId: number, id: number) => ['tickets', 'detail', eventId, id] as const,
  types: ['tickets', 'types'] as const,
  registration: (eventId: number) => ['tickets', 'registration', eventId] as const,
  events: (query: TicketEventPickQuery) => ['tickets', 'events', query] as const,
}

/** Refetches the lists and the open ticket after a change. */
const invalidateTickets = async (client: QueryClient): Promise<void> => {
  await Promise.all([client.invalidateQueries({ queryKey: ticketKeys.lists }), client.invalidateQueries({ queryKey: ticketKeys.details })])
}

/** One page of the tickets of the event; the previous rows stay on screen while the next page loads. No event (id 0), no call. */
export const useTicketList = (query: TicketQuery) =>
  useQuery({ queryKey: ticketKeys.list(query), queryFn: () => ticketService.list(query), select: (result) => result.data, enabled: query.eventId > 0, placeholderData: keepPreviousData })

/** The ticket of the edit form, read from the API every time the page opens (never from a cache). No id, no call. */
export const useTicket = (eventId: number, id: number | undefined) =>
  useQuery({
    queryKey: ticketKeys.detail(eventId, id ?? 0),
    queryFn: () => ticketService.get(eventId, id ?? 0),
    select: (result) => result.data,
    enabled: id !== undefined,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })

/** The ticket types of the parish for the select of the form. */
export const useTicketTypes = () => useQuery({ queryKey: ticketKeys.types, queryFn: () => ticketService.types(), select: (result) => result.data })

/** The first page of the events that match the typed text, for the event picker; the previous page stays while the next one loads. */
export const useTicketEventPicks = (query: TicketEventPickQuery) =>
  useQuery({ queryKey: ticketKeys.events(query), queryFn: () => ticketService.events(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateTicket() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: TicketInput }): Promise<ApiResult<number>> => ticketService.create(eventId, input),
    onSuccess: () => invalidateTickets(client),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the tickets refetch. */
export function useUpdateTicket() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, input }: { eventId: number; id: number; input: TicketInput }): Promise<ApiResult<null>> => ticketService.update(eventId, id, input),
    onSuccess: () => invalidateTickets(client),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the tickets refetch (the discounts of the ticket are gone with it). */
export function useDeleteTicket() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => ticketService.remove(eventId, id),
    onSuccess: async () => {
      await invalidateTickets(client)
      await client.invalidateQueries({ queryKey: ['discounts'] })
    },
  })
}

/** True/false when the registration of the event is on/off; undefined while it loads or when the call fails (the page then shows no warning). */
export const useRegistrationOpen = (eventId: number | undefined) =>
  useQuery({
    queryKey: ticketKeys.registration(eventId ?? 0),
    queryFn: () => ticketService.registrationOpen(eventId ?? 0),
    select: (result) => result.data.isRegistrationEnabled,
    enabled: eventId !== undefined,
    retry: false,
  })
