import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { FamilyImportCommit, FamilyImportFamilyRow, FamilyImportMemberRow, FamilyImportSummary, ImportRowQuery } from '../types/FamilyImport.types'

const route = (action: string) => apiPath('parish', 'FamilyImport', action)

/**
 * The families and members Excel import (Parish API, `FamilyImportController`, feature 5): the template, the pending upload with its family and
 * member rows, the upload (a multipart form with the file as `File`), the confirm and the discard. The parish is never sent; the API checks every
 * row and imports a family whole or not at all. Every method returns an `ApiResult` with the API's message (rule F-11), except `template`.
 */
export const familyImportService = {
  /** The template (a Families and a Members sheet) with the parish's drop-down lists; fetched with the bearer token and saved by the page. */
  template: async (): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetFamilyTemplate'), { responseType: 'blob' }),

  /** The pending upload with its counts; `data` is null when nothing is pending. */
  summary: async (): Promise<ApiResult<FamilyImportSummary | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilyImportSummary | null>>(route('GetFamilyImport'))),

  familyRows: async (query: ImportRowQuery): Promise<ApiResult<PagedResult<FamilyImportFamilyRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FamilyImportFamilyRow>>>(route('GetFamilyImportRows'), { params: query })),

  memberRows: async (query: ImportRowQuery): Promise<ApiResult<PagedResult<FamilyImportMemberRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FamilyImportMemberRow>>>(route('GetMemberImportRows'), { params: query })),

  /** Uploads the filled template; it replaces the pending upload and answers its summary. */
  upload: async (file: File): Promise<ApiResult<FamilyImportSummary>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<FamilyImportSummary>>(route('UploadFamilyFile'), toFormData({ File: file }))),

  /** Saves the families without an error of the reviewed upload with their members. */
  confirm: async (batchId: number): Promise<ApiResult<FamilyImportCommit>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<FamilyImportCommit>>(route('ConfirmFamilyImport'), { batchId })),

  discard: async (): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DiscardFamilyImport'))),
}
