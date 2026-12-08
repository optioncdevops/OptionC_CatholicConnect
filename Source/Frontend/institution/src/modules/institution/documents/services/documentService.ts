import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { DocumentTypeOption, InstitutionDocumentDetail, InstitutionDocumentQuery, InstitutionDocumentRow, InstitutionDocumentUpdateInput, InstitutionDocumentUploadInput } from '../types/Document.types'

const route = (action: string) => apiPath('institution', 'InstitutionDocument', action)

/**
 * Documents (Institution API, `InstitutionDocumentController`, feature 4): the institution's charters, decrees, agreements, licences and certificates. The list is paged,
 * sorted (`type`, `title`, `documentDate`, `validTo`, `uploadedAt`) and searched on the server (rule F-14); an upload is a multipart form, an edit JSON, ids travel in the
 * query string. The institution is never sent: the API takes it from the token. Every method returns an `ApiResult` with the API's message (rule F-11), except
 * `download`, which is the file itself.
 */
export const documentService = {
  list: async (query: InstitutionDocumentQuery): Promise<ApiResult<PagedResult<InstitutionDocumentRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<InstitutionDocumentRow>>>(route('GetDocuments'), { params: query })),

  get: async (id: number): Promise<ApiResult<InstitutionDocumentDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionDocumentDetail>>(route('GetDocumentById'), { params: { id } })),

  types: async (): Promise<ApiResult<DocumentTypeOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DocumentTypeOption[]>>(route('GetDocumentTypes'))),

  /** The file of one document (it needs the bearer token, so it is fetched as a blob and saved by the page). */
  download: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetDocumentFile'), { params: { id }, responseType: 'blob' }),

  /** Uploads a document; the answer's data is the new id (201). */
  upload: async (input: InstitutionDocumentUploadInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveDocument'), toFormData({ ...input }))),

  update: async (input: InstitutionDocumentUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateDocument'), input)),

  /** Deletes a document; the API removes its stored file too. */
  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteDocument'), { params: { id } })),
}
