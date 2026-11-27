import { useQuery } from '@tanstack/react-query'
import { eventBandService } from '../services/eventBandService'

/** Reads the event of an event page for its header; the header is a nicety, so a failed call is not retried and shows nothing. */
export const useEventBand = (eventId: number) =>
  useQuery({
    queryKey: ['events', 'band', eventId] as const,
    queryFn: () => eventBandService.get(eventId),
    select: (result) => result.data,
    enabled: eventId > 0,
    retry: false,
    staleTime: 60_000,
    refetchOnWindowFocus: false,
  })

/** The currency code of an event (`USD`), or `''` while it loads: the amount fields and tables of the event's pages show it so no amount is read without a currency. */
export const useEventCurrency = (eventId: number | undefined): string => useEventBand(eventId ?? 0).data?.currencyCode ?? ''

/** The module switches of an event for its tab row, read every time a page opens (a switch just changed on Event Settings shows at once). Same cache key as the events module. */
export const useEventTabSwitches = (eventId: number) =>
  useQuery({
    queryKey: ['events', 'switches', eventId] as const,
    queryFn: () => eventBandService.switches(eventId),
    select: (result) => result.data,
    enabled: eventId > 0,
    retry: false,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })
