import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { ImportRowQuery, StaffImportCommit, StaffImportRow, StaffImportSummary } from '../types/StaffImport.types'

const route = (action: string) => apiPath('parish', 'StaffImport', action)

/**
 * The staff Excel import (Parish API, `StaffImportController`, feature 7): the template, the pending upload and its rows, the upload (a multipart
 * form with the file as `File`), the confirm and the discard. The parish is never sent; the API checks every row. Every method returns an
 * `ApiResult` with the API's message (rule F-11), except `template`, which is the workbook itself.
 */
export const staffImportService = {
  /** The template with the parish's drop-down lists (.xlsx); it needs the bearer token, so it is fetched and saved by the page. */
  template: async (): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetStaffTemplate'), { responseType: 'blob' }),

  /** The pending upload with its counts; `data` is null when nothing is pending. */
  summary: async (): Promise<ApiResult<StaffImportSummary | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StaffImportSummary | null>>(route('GetStaffImport'))),

  rows: async (query: ImportRowQuery): Promise<ApiResult<PagedResult<StaffImportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StaffImportRow>>>(route('GetStaffImportRows'), { params: query })),

  /** Uploads the filled template; it replaces the pending upload and answers its summary. */
  upload: async (file: File): Promise<ApiResult<StaffImportSummary>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StaffImportSummary>>(route('UploadStaffFile'), toFormData({ File: file }))),

  /** Saves the rows without an error of the reviewed upload. */
  confirm: async (batchId: number): Promise<ApiResult<StaffImportCommit>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StaffImportCommit>>(route('ConfirmStaffImport'), { batchId })),

  discard: async (): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DiscardStaffImport'))),
}
