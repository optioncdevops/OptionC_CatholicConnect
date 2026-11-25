import { useQuery } from '@tanstack/react-query'
import { eventsCalendarService } from '../services/eventsCalendarService'

/** Query keys of the events calendar module. */
export const eventsCalendarKeys = {
  all: ['events-calendar'] as const,
  window: (startDate: string, endDate: string) => [...eventsCalendarKeys.all, startDate, endDate] as const,
  detail: (eventId: number) => [...eventsCalendarKeys.all, 'detail', eventId] as const,
  cover: (eventId: number, imageId: number) => [...eventsCalendarKeys.all, 'cover', eventId, imageId] as const,
}

/** The events that overlap the window of dates shown by the calendar. */
export const useEventsCalendar = (startDate: string, endDate: string) =>
  useQuery({ queryKey: eventsCalendarKeys.window(startDate, endDate), queryFn: () => eventsCalendarService.entries(startDate, endDate), select: (result) => result.data, enabled: startDate !== '' && endDate !== '' })

/** The description and cover images of one event, read when its details card opens (kept for a minute, so a second hover shows at once). */
export const useCalendarEventDetail = (eventId: number) =>
  useQuery({ queryKey: eventsCalendarKeys.detail(eventId), queryFn: () => eventsCalendarService.detail(eventId), select: (result) => result.data, staleTime: 60_000, retry: false, refetchOnWindowFocus: false })

/** The cover image file of an event, read once its id is known; nothing is read for an event without an image. */
export const useCalendarCoverImage = (eventId: number, imageId: number | undefined) =>
  useQuery({ queryKey: eventsCalendarKeys.cover(eventId, imageId ?? 0), queryFn: () => eventsCalendarService.coverImage(eventId, imageId ?? 0), enabled: imageId !== undefined, staleTime: 300_000, retry: false, refetchOnWindowFocus: false })

/** The organizer logo file of an event, read only when the event has a logo and no cover image. */
export const useCalendarLogoImage = (eventId: number, fileName: string | null | undefined, enabled: boolean) =>
  useQuery({ queryKey: [...eventsCalendarKeys.all, 'logo', eventId, fileName ?? ''] as const, queryFn: () => eventsCalendarService.logoImage(eventId), enabled: enabled && Boolean(fileName), staleTime: 300_000, retry: false, refetchOnWindowFocus: false })
