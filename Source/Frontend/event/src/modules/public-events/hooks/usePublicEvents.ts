import { keepPreviousData, useQueries, useQuery } from '@tanstack/react-query'
import { publicEventService } from '../services/publicEventService'
import type { CheckoutLine, LinePreview, PublicFileKind } from '../types/PublicEvent.types'

/** Query keys of the public events module. */
export const publicEventKeys = {
  detail: (eventId: number) => ['public-events', 'detail', eventId] as const,
  contacts: (eventId: number) => ['public-events', 'contacts', eventId] as const,
  tickets: (eventId: number) => ['public-events', 'tickets', eventId] as const,
  preview: (eventId: number, ticketId: number, quantity: number) => ['public-events', 'preview', eventId, ticketId, quantity] as const,
  file: (eventId: number, kind: PublicFileKind, id: number) => ['public-events', 'file', eventId, kind, id] as const,
}

/** The public page of an event. No event (undefined), no call. */
export const usePublicEvent = (eventId: number | undefined) =>
  useQuery({ queryKey: publicEventKeys.detail(eventId ?? 0), queryFn: () => publicEventService.get(eventId ?? 0), select: (result) => result.data, enabled: eventId !== undefined })

/** The ticket picker of an event; fresh on every visit, because what is left changes. */
export const usePublicTickets = (eventId: number | undefined) =>
  useQuery({ queryKey: publicEventKeys.tickets(eventId ?? 0), queryFn: () => publicEventService.tickets(eventId ?? 0), select: (result) => result.data, enabled: eventId !== undefined, gcTime: 0 })

/** The server price of every line of the order, in the order of the lines; the last price stays while a new quantity loads. */
export const usePricePreviews = (eventId: number | undefined, lines: readonly CheckoutLine[]): LinePreview[] =>
  useQueries({
    queries: lines.map((line) => ({
      queryKey: publicEventKeys.preview(eventId ?? 0, line.ticketId, line.quantity),
      queryFn: () => publicEventService.pricePreview({ eventId: eventId ?? 0, ticketId: line.ticketId, quantity: line.quantity }),
      select: (result: Awaited<ReturnType<typeof publicEventService.pricePreview>>) => result.data,
      enabled: eventId !== undefined,
      retry: false,
      placeholderData: keepPreviousData,
    })),
    combine: (results) => results.map((result, index): LinePreview => ({ ticketId: lines[index]?.ticketId ?? 0, data: result.data, error: result.error, isFetching: result.isFetching })),
  })

/** A public image of an event as a file; no id, no call. A missing image is not an error to show: the frame shows its placeholder. */
export const usePublicEventFile = (eventId: number, kind: PublicFileKind, id: number | undefined) =>
  useQuery({
    queryKey: publicEventKeys.file(eventId, kind, id ?? 0),
    queryFn: () => publicEventService.file(eventId, kind, id ?? 0),
    enabled: id !== undefined,
    retry: false,
    staleTime: Infinity,
  })

/** The people in charge of a public event; no event (undefined), no call, and no retry: a failure only leaves the card out. */
export const usePublicEventContacts = (eventId: number | undefined) =>
  useQuery({ queryKey: publicEventKeys.contacts(eventId ?? 0), queryFn: () => publicEventService.contacts(eventId ?? 0), select: (result) => result.data, enabled: eventId !== undefined, retry: false })
