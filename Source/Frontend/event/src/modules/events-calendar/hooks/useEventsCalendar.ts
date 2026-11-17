import { useQuery } from '@tanstack/react-query'
import { eventsCalendarService } from '../services/eventsCalendarService'

/** Query keys of the events calendar module. */
export const eventsCalendarKeys = {
  all: ['events-calendar'] as const,
  window: (startDate: string, endDate: string) => [...eventsCalendarKeys.all, startDate, endDate] as const,
}

/** The events that overlap the window of dates shown by the calendar. */
export const useEventsCalendar = (startDate: string, endDate: string) =>
  useQuery({ queryKey: eventsCalendarKeys.window(startDate, endDate), queryFn: () => eventsCalendarService.entries(startDate, endDate), select: (result) => result.data, enabled: startDate !== '' && endDate !== '' })
