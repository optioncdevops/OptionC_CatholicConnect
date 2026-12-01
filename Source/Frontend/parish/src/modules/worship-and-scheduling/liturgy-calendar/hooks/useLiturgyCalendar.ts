import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { liturgyCalendarService } from '../services/liturgyCalendarService'

/** Query keys of the Liturgy Calendar module. */
export const liturgyCalendarKeys = {
  all: ['liturgy-calendar'] as const,
  range: (fromDate: string, toDate: string) => ['liturgy-calendar', fromDate, toDate] as const,
}

/** The readings between two days; the previous month stays on screen while the next one loads. */
export const useLiturgyReadings = (fromDate: string, toDate: string) =>
  useQuery({
    queryKey: liturgyCalendarKeys.range(fromDate, toDate),
    queryFn: () => liturgyCalendarService.readings(fromDate, toDate),
    select: (result) => result.data,
    placeholderData: keepPreviousData,
    enabled: fromDate !== '' && toDate !== '',
  })