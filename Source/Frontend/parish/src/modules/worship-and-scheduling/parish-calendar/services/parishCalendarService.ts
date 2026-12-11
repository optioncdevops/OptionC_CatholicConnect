import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { CalendarCategory, CalendarItem, CalendarItemInput, CalendarItemUpdateInput, LiturgyReading, ParishCalendarEntry } from '../types/ParishCalendar.types'

const route = (action: string) => apiPath('parish', 'ParishCalendar', action)

/**
 * Parish Calendar (Parish API, `ParishCalendarController`, feature 58): every dated entry of the parish between two days (`yyyy-MM-dd`, at most 62 days), the
 * active categories, and the add, update and delete of the calendar's own items; the readings of one day come from `LiturgyCalendarController` (the same
 * feature). Ids travel in the query string, a save is JSON; the parish is never sent. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const parishCalendarService = {
  entries: async (fromDate: string, toDate: string): Promise<ApiResult<ParishCalendarEntry[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ParishCalendarEntry[]>>(route('GetParishCalendar'), { params: { fromDate, toDate } })),

  /** The active categories with their colour tone, in their order. */
  categories: async (): Promise<ApiResult<CalendarCategory[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CalendarCategory[]>>(route('GetParishCalendarOptions'))),

  get: async (id: number): Promise<ApiResult<CalendarItem>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CalendarItem>>(route('GetCalendarItem'), { params: { id } })),

  /** Saves a new item; the answer's data is the new id (201). */
  create: async (input: CalendarItemInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveCalendarItem'), input)),

  update: async (input: CalendarItemUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateCalendarItem'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteCalendarItem'), { params: { id } })),

  /** The readings of one day (`yyyy-MM-dd`), for the details of a reading entry. */
  readings: async (date: string): Promise<ApiResult<LiturgyReading[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LiturgyReading[]>>(apiPath('parish', 'LiturgyCalendar', 'GetLiturgyCalendar'), { params: { fromDate: date, toDate: date } })),
}
