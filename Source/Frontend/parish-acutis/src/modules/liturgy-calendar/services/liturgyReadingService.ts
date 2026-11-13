import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { LiturgyCalendarItem, LiturgyImportCommitResult, LiturgyImportResult, LiturgyReading, LiturgyReadingInput, LiturgyReadingQuery, LiturgyReadingSummary } from '../types/LiturgyReading.types'

const route = (action: string) => apiPath('parishAcutis', 'LiturgyReading', action)

/**
 * The liturgy readings of the Acutis portal (ParishAcutis API, `LiturgyReadingController`): the grid is paged, sorted and searched on the
 * server (rule F-14), the calendar is loaded by the visible date range, ids travel in the query string and a save is JSON. Every method
 * returns an `ApiResult` with the API's message (rule F-11). Never an audit column: the API takes the user from the token.
 */
export const liturgyReadingService = {
  list: async (query: LiturgyReadingQuery): Promise<ApiResult<PagedResult<LiturgyReadingSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<LiturgyReadingSummary>>>(route('GetReadings'), { params: query })),

  /** The readings between two dates, both included (`yyyy-MM-dd`, at most 62 days apart), by date: a plain list for the month grid. */
  calendar: async (from: string, to: string): Promise<ApiResult<LiturgyCalendarItem[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LiturgyCalendarItem[]>>(route('GetCalendar'), { params: { from, to } })),

  /** One reading in full, for the popup and the edit form; an unknown or deleted reading is a 404. */
  get: async (id: number): Promise<ApiResult<LiturgyReading>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LiturgyReading>>(route('GetReading'), { params: { id } })),

  /** Adds a reading; the answer's data is the new id. A date that already has a reading is a 409. */
  create: async (input: LiturgyReadingInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveReading'), input)),

  /** Replaces all nine content fields of a reading. */
  update: async (id: number, input: LiturgyReadingInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateReading'), { id, ...input })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteReading'), { params: { id } })),

  /** The Excel template of the import (one worksheet, the nine columns, the required ones marked with *) as a file; it needs the bearer token, so the browser cannot fetch it by link. */
  template: async (): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetTemplate'), { responseType: 'blob' }),

  /** Checks the workbook without saving anything: the counts, every row and every error (a problem with the file itself is a 400 or 422). */
  importValidate: async (file: File): Promise<ApiResult<LiturgyImportResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<LiturgyImportResult>>(route('ImportValidate'), toFormData({ file }))),

  /** Saves every row of the workbook in one transaction, or none: a file with errors is a 422 (the body holds the errors), a date that already has a reading a 409. */
  importCommit: async (file: File): Promise<ApiResult<LiturgyImportCommitResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<LiturgyImportCommitResult>>(route('ImportCommit'), toFormData({ file }))),
}
