import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { ImportRowQuery, SacramentImportCommit, SacramentImportRegister, SacramentImportRow, SacramentImportSummary } from '../types/SacramentImport.types'

const route = (register: SacramentImportRegister, action: string) => apiPath('parish', register.controller, action)

/**
 * The register Excel imports (Parish API, `BaptismImportController`, `EucharistImportController`, `ConfirmationImportController`, `MatrimonyImportController`;
 * features 9 to 12): the template, the pending upload and its rows, the upload (a multipart form with the file as `File`), the confirm and the discard. The
 * parish is never sent; the API checks every row with the rules of the register form. Every method returns an `ApiResult` with the API's message (rule F-11),
 * except `template`, which is the workbook itself.
 */
export const sacramentImportService = {
  /** The template of the register (.xlsx); it needs the bearer token, so it is fetched and saved by the page. */
  template: async (register: SacramentImportRegister): Promise<Blob> =>
    await httpClient.get<Blob>(route(register, `Get${register.action}Template`), { responseType: 'blob' }),

  /** The pending upload with its counts; `data` is null when nothing is pending. */
  summary: async (register: SacramentImportRegister): Promise<ApiResult<SacramentImportSummary | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SacramentImportSummary | null>>(route(register, `Get${register.action}Import`))),

  rows: async (register: SacramentImportRegister, query: ImportRowQuery): Promise<ApiResult<PagedResult<SacramentImportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SacramentImportRow>>>(route(register, `Get${register.action}ImportRows`), { params: query })),

  /** Uploads the filled template; it replaces the pending upload and answers its summary. */
  upload: async (register: SacramentImportRegister, file: File): Promise<ApiResult<SacramentImportSummary>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<SacramentImportSummary>>(route(register, `Upload${register.action}File`), toFormData({ File: file }))),

  /** Saves the rows without an error of the reviewed upload. */
  confirm: async (register: SacramentImportRegister, batchId: number): Promise<ApiResult<SacramentImportCommit>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<SacramentImportCommit>>(route(register, `Confirm${register.action}Import`), { batchId })),

  discard: async (register: SacramentImportRegister): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(register, `Discard${register.action}Import`))),
}
