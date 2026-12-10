import { keepPreviousData, useMutation, useQueries, useQuery } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { publicEventService } from '../services/publicEventService'
import type { CheckoutLine, LinePreview, PledgeInput, PublicFileKind } from '../types/PublicEvent.types'

/** Query keys of the public events module. */
export const publicEventKeys = {
  list: (query: PageQuery) => ['public-events', 'list', query] as const,
  link: (token: string) => ['public-events', 'link', token] as const,
  detail: (eventId: number) => ['public-events', 'detail', eventId] as const,
  tickets: (eventId: number) => ['public-events', 'tickets', eventId] as const,
  form: (eventId: number) => ['public-events', 'form', eventId] as const,
  preview: (eventId: number, ticketId: number, quantity: number) => ['public-events', 'preview', eventId, ticketId, quantity] as const,
  file: (eventId: number, kind: PublicFileKind, id: number) => ['public-events', 'file', eventId, kind, id] as const,
}

/** One page of the public events for the find-events list; the previous cards stay on screen while the next page loads. */
export const usePublicEventList = (query: PageQuery) =>
  useQuery({ queryKey: publicEventKeys.list(query), queryFn: () => publicEventService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The event of an encrypted public link; a link never changes, so the answer is kept. No token, no call. */
export const useResolvePublicLink = (token: string | undefined) =>
  useQuery({ queryKey: publicEventKeys.link(token ?? ''), queryFn: () => publicEventService.resolveLink(token ?? ''), select: (result) => result.data.eventId, enabled: token !== undefined, retry: false, staleTime: Infinity })

/** The public page of an event. No event (undefined), no call. */
export const usePublicEvent = (eventId: number | undefined) =>
  useQuery({ queryKey: publicEventKeys.detail(eventId ?? 0), queryFn: () => publicEventService.get(eventId ?? 0), select: (result) => result.data, enabled: eventId !== undefined })

/** The registration form of an event (shown above the tickets). No event (undefined), no call. */
export const usePublicRegistrationForm = (eventId: number | undefined) =>
  useQuery({ queryKey: publicEventKeys.form(eventId ?? 0), queryFn: () => publicEventService.registrationForm(eventId ?? 0), select: (result) => result.data, enabled: eventId !== undefined, retry: false })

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

/** Records a pledge; answers with the `ApiResult` for the page's toast. */
export const useDonate = () =>
  useMutation({ mutationFn: (input: PledgeInput): Promise<ApiResult<number>> => publicEventService.donate(input) })
